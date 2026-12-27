import re
from dataclasses import dataclass

LITERAL_START = re.compile(r'\$?"')
CONCATENATION = re.compile(r'\s*\+\s*(?=\$?")')
LETTER_ESCAPES = {"n": "\n", "t": "\t", "r": "\r", "0": "\0", '"': '"', "\\": "\\", "'": "'"}


@dataclass
class TextChain:
    start: int
    end: int
    template: str
    is_interpolated: bool
    literal_starts: list


class CSharpTextScanner:
    def __init__(self, source):
        self.source = source

    def find_chains(self, start=0, end=None):
        end = len(self.source) if end is None else end
        chains, position = [], start
        while position < end:
            position = self.skip_ignored(position)
            if position >= end:
                break
            if self.is_literal(position):
                chain, nested = self.read_chain(position)
                chains.append(chain)
                chains.extend(nested)
                position = chain.end
                continue
            position += 1
        return chains

    def skip_ignored(self, position):
        source = self.source
        if source.startswith("//", position):
            line_end = source.find("\n", position)
            return len(source) if line_end < 0 else line_end
        if source.startswith("'", position):
            character = re.compile(r"'(\\.[^']*|[^\\'])'").match(source, position)
            return character.end() if character else position + 1
        if source.startswith('@"', position):
            return re.compile(r'@"(?:[^"]|"")*"').match(source, position).end()
        if source.startswith('"""', position):
            return source.index('"""', position + 3) + 3
        return position

    def is_literal(self, position):
        return LITERAL_START.match(self.source, position) is not None

    def read_chain(self, position):
        chain = TextChain(position, position, "", False, [])
        nested, hole_count = [], 0
        while True:
            chain.literal_starts.append(position)
            is_interpolated = self.source[position] == "$"
            chain.is_interpolated |= is_interpolated
            template, chain.end, holes = self.read_literal(position, is_interpolated, hole_count)
            chain.template += template
            hole_count += len(holes)
            for hole_start, hole_end in holes:
                nested.extend(self.find_chains(hole_start, hole_end))
            following = CONCATENATION.match(self.source, chain.end)
            if following is None:
                break
            position = following.end()
        if not chain.is_interpolated:
            chain.template = chain.template.replace("{{", "{").replace("}}", "}")
        return chain, nested

    def read_literal(self, position, is_interpolated, hole_count):
        source, template, holes = self.source, [], []
        position += 2 if is_interpolated else 1
        while source[position] != '"':
            character = source[position]
            if character == "\\":
                text, position = self.read_escape(position)
                template.append(text)
                continue
            if character in "{}" and source.startswith(character * 2, position) and is_interpolated:
                template.append(character * 2)
                position += 2
                continue
            if character == "{" and is_interpolated:
                hole_end, format_text = self.read_hole(position + 1)
                holes.append((position + 1, hole_end - 1 - len(format_text)))
                template.append("{%d%s}" % (hole_count + len(holes) - 1, format_text))
                position = hole_end
                continue
            template.append(character * 2 if character in "{}" else character)
            position += 1
        return "".join(template), position + 1, holes

    def read_values(self, chain):
        values = []
        for start in chain.literal_starts:
            _, _, holes = self.read_literal(start, self.source[start] == "$", 0)
            values.extend(self.source[hole_start:hole_end] for hole_start, hole_end in holes)
        return values

    def read_escape(self, position):
        code = self.source[position + 1]
        if code == "u":
            return chr(int(self.source[position + 2:position + 6], 16)), position + 6
        return LETTER_ESCAPES[code], position + 2

    def read_hole(self, position):
        depth, format_start = 0, None
        while True:
            position = self.skip_ignored(position)
            if self.is_literal(position):
                position = self.read_chain(position)[0].end
                continue
            character = self.source[position]
            if character in "([{":
                depth += 1
            elif character in ")]" or (character == "}" and depth > 0):
                depth -= 1
            elif character == "}":
                format_text = "" if format_start is None else self.source[format_start:position]
                return position + 1, format_text
            elif character == ":" and depth == 0 and format_start is None:
                format_start = position
            position += 1
