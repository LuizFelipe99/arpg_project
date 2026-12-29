import hashlib
import json
import zlib

GEAR = [int.from_bytes(hashlib.sha256(bytes([value])).digest()[:8], "little") for value in range(256)]
HASH_LIMIT = (1 << 64) - 1
HASH_WINDOW = 64
MINIMUM_BLOCK = 8 * 1024
MAXIMUM_BLOCK = 256 * 1024
BOUNDARY_MASK = ((1 << 15) - 1) << 49


def find_block_end(content, start):
    limit = min(start + MAXIMUM_BLOCK, len(content))
    first_boundary = start + MINIMUM_BLOCK
    if first_boundary >= limit:
        return limit

    rolling_hash = 0
    for position in range(first_boundary - HASH_WINDOW, limit):
        rolling_hash = ((rolling_hash << 1) + GEAR[content[position]]) & HASH_LIMIT
        if position >= first_boundary and not rolling_hash & BOUNDARY_MASK:
            return position + 1
    return limit


def split_content(content):
    start = 0
    while start < len(content):
        end = find_block_end(content, start)
        yield content[start:end]
        start = end


def pack_files(entries, data_path, index_path):
    offset = 0
    files = []
    with data_path.open("wb") as data:
        for path, name in entries:
            blocks = []
            for block in split_content(path.read_bytes()):
                packed = zlib.compress(block, 9)
                data.write(packed)
                blocks.append({
                    "sha256": hashlib.sha256(block).hexdigest(),
                    "size": len(block),
                    "offset": offset,
                    "packedSize": len(packed),
                })
                offset += len(packed)
            files.append({"path": name, "blocks": blocks})
    index_path.write_text(json.dumps({"files": files}, separators=(",", ":")), encoding="utf-8")
