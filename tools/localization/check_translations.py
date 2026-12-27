import argparse
import json
import re
import sys
from pathlib import Path

from csharp_texts import CSharpTextScanner

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
DATA_DIRECTORY = PROJECT_DIRECTORY / "data"
CODE_TRANSLATIONS_PATH = DATA_DIRECTORY / "translations_en.json"
SCENE_TRANSLATIONS_PATH = DATA_DIRECTORY / "translations_en_scenes.json"
TABLE_LOCALIZER_PATH = PROJECT_DIRECTORY / "scripts" / "Core" / "TableLocalizer.cs"
LOCALIZED_CALL = re.compile(r"\bLocaliz(?:e|able)\(\s*$")
SCENE_TEXT = re.compile(r'^(?:text|tooltip_text|placeholder_text) = "((?:[^"\\]|\\.)*)"', re.MULTILINE)
VALUE = re.compile(r"\{(\d+)(:[^}]*)?\}")
LETTER = re.compile(r"[^\W\d_]{2}")
CONSTANT = re.compile(r"const string (\w+)")


def find_code_texts():
    texts = {}
    for path in sorted((PROJECT_DIRECTORY / "scripts").rglob("*.cs")):
        source = path.read_text(encoding="utf-8")
        for chain in CSharpTextScanner(source).find_chains():
            if LOCALIZED_CALL.search(source, max(0, chain.start - 40), chain.start):
                texts.setdefault(chain.template, str(path.relative_to(PROJECT_DIRECTORY)))
    return texts


def find_server_texts():
    texts = {}
    for path in sorted((PROJECT_DIRECTORY / "server" / "Arpg.Api").glob("*/*Error.cs")):
        for chain in CSharpTextScanner(path.read_text(encoding="utf-8")).find_chains():
            if " " in chain.template:
                texts.setdefault(chain.template, str(path.relative_to(PROJECT_DIRECTORY)))
    return texts


def find_constant_texts():
    texts = {}
    for path in sorted((PROJECT_DIRECTORY / "scripts").rglob("*.cs")):
        source = path.read_text(encoding="utf-8")
        scanner, constants = CSharpTextScanner(source), set(CONSTANT.findall(source))
        for chain in scanner.find_chains():
            if not chain.is_interpolated or not LOCALIZED_CALL.search(source, max(0, chain.start - 40), chain.start):
                continue
            if all(value in constants for value in scanner.read_values(chain)):
                texts[chain.template] = str(path.relative_to(PROJECT_DIRECTORY))
    return texts


def read_text_properties():
    source = TABLE_LOCALIZER_PATH.read_text(encoding="utf-8")
    declaration = source[source.index("TextProperties"):source.index("];")]
    return set(re.findall(r'"(\w+)"', declaration))


def collect_table_texts(node, is_text, text_properties, table_name, texts):
    if isinstance(node, dict):
        for name, value in node.items():
            collect_table_texts(value, is_text or name in text_properties, text_properties, table_name, texts)
    elif isinstance(node, list):
        for value in node:
            collect_table_texts(value, is_text, text_properties, table_name, texts)
    elif is_text and isinstance(node, str) and LETTER.search(node):
        texts.setdefault(node, table_name)


def find_table_texts():
    texts, text_properties = {}, read_text_properties()
    for path in sorted(DATA_DIRECTORY.glob("*.json")):
        if path in (CODE_TRANSLATIONS_PATH, SCENE_TRANSLATIONS_PATH):
            continue
        content = json.loads(path.read_text(encoding="utf-8"))
        collect_table_texts(content, False, text_properties, f"data/{path.name}", texts)
    return texts


def find_scene_texts():
    texts = {}
    for path in sorted((PROJECT_DIRECTORY / "scenes").glob("*.tscn")):
        for literal in SCENE_TEXT.findall(path.read_text(encoding="utf-8")):
            text = re.sub(r"\\(.)", r"\1", literal)
            if LETTER.search(text):
                texts.setdefault(text, f"scenes/{path.name}")
    return texts


def report(title, texts):
    print(f"{title}: {len(texts)}")
    for text, origin in texts.items():
        print(f"  {origin}: {json.dumps(text, ensure_ascii=False)}")


def check(texts, translations_path):
    translations = json.loads(translations_path.read_text(encoding="utf-8"))
    missing = {text: origin for text, origin in texts.items() if text not in translations}
    unused = {text: translations_path.name for text in translations if text not in texts}
    broken = {
        text: texts[text] for text, translation in translations.items()
        if text in texts and set(VALUE.findall(text)) != set(VALUE.findall(translation))
    }
    report(f"Sem tradução em {translations_path.name}", missing)
    report(f"Tradução sem uso em {translations_path.name}", unused)
    report(f"Valores diferentes do original em {translations_path.name}", broken)
    return missing, broken


def main():
    parser = argparse.ArgumentParser(description="Mostra os textos do jogo que ainda não têm tradução para o inglês.")
    parser.add_argument("--missing", type=Path, help="grava os textos sem tradução neste arquivo JSON")
    arguments = parser.parse_args()
    missing, broken = check(find_table_texts() | find_server_texts() | find_code_texts(), CODE_TRANSLATIONS_PATH)
    missing_in_scenes, broken_in_scenes = check(find_scene_texts(), SCENE_TRANSLATIONS_PATH)
    constant_texts = find_constant_texts()
    report("Só com constantes: deixe a constante fora do Localize", constant_texts)
    if arguments.missing:
        content = json.dumps(dict.fromkeys([*missing, *missing_in_scenes], ""), ensure_ascii=False, indent=2)
        arguments.missing.write_text(content + "\n", encoding="utf-8")
    sys.exit(1 if missing or broken or missing_in_scenes or broken_in_scenes or constant_texts else 0)


if __name__ == "__main__":
    main()
