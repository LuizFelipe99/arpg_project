import argparse
import hashlib
import json
import zipfile
from pathlib import Path

from content_blocks import pack_files

GAME_PACKAGE = "game"
RUNTIME_PACKAGE = "runtime"
GAME_ASSEMBLY_PREFIX = "ArpgBase."
GAME_EXECUTABLE = "ARPG Base.exe"
GAME_CONTENT = "ARPG Base.pck"
LAUNCHER_NAME = "ArpgLauncher.exe"
MANIFEST_NAME = "manifest.json"


def hash_file(path):
    with path.open("rb") as content:
        return hashlib.file_digest(content, "sha256").hexdigest()


def describe_file(path, name):
    return {"path": name, "sha256": hash_file(path), "size": path.stat().st_size}


def describe_asset(path, base_url):
    return {"url": f"{base_url}/{path.name}", "sha256": hash_file(path), "size": path.stat().st_size}


def choose_package(path):
    is_game_file = path.suffix == ".pck" or path.name.startswith(GAME_ASSEMBLY_PREFIX)
    return GAME_PACKAGE if is_game_file else RUNTIME_PACKAGE


def create_package(name, files, game_directory, output_directory, base_url):
    archive_path = output_directory / f"{name}.zip"
    entries = [(path, path.relative_to(game_directory).as_posix()) for path in files]
    with zipfile.ZipFile(archive_path, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
        for path, entry_name in entries:
            archive.write(path, entry_name)

    data_path = output_directory / f"{name}.blocks"
    index_path = output_directory / f"{name}.index.json"
    pack_files(entries, data_path, index_path)
    blocks = {"index": describe_asset(index_path, base_url), "data": describe_asset(data_path, base_url)}
    described_files = [describe_file(path, entry_name) for path, entry_name in entries]
    content_hash = hashlib.sha256("".join(file["sha256"] for file in described_files).encode()).hexdigest()
    print(f"{name}: {archive_path.stat().st_size} bytes, conteúdo {content_hash}")
    return {"name": name, **describe_asset(archive_path, base_url), "files": described_files, "blocks": blocks}


def require_complete_export(game_directory):
    missing = [name for name in (GAME_EXECUTABLE, GAME_CONTENT) if not (game_directory / name).is_file()]
    if missing or not any(game_directory.glob("data_*/ArpgBase.dll")):
        raise SystemExit(f"Exportação incompleta em {game_directory}: {missing or 'ArpgBase.dll'}")


def parse_arguments():
    parser = argparse.ArgumentParser()
    parser.add_argument("--game", type=Path, required=True)
    parser.add_argument("--launcher", type=Path, required=True)
    parser.add_argument("--launcher-version", required=True)
    parser.add_argument("--version", required=True)
    parser.add_argument("--notes", type=Path, required=True)
    parser.add_argument("--base-url", required=True)
    parser.add_argument("--output", type=Path, required=True)
    return parser.parse_args()


def main():
    arguments = parse_arguments()
    require_complete_export(arguments.game)
    arguments.output.mkdir(parents=True, exist_ok=True)
    launcher_path = arguments.output / LAUNCHER_NAME
    launcher_path.write_bytes(arguments.launcher.read_bytes())
    game_files = sorted(path for path in arguments.game.rglob("*") if path.is_file())
    packages = [
        create_package(
            name,
            [path for path in game_files if choose_package(path) == name],
            arguments.game,
            arguments.output,
            arguments.base_url)
        for name in (RUNTIME_PACKAGE, GAME_PACKAGE)
    ]
    manifest = {
        "version": arguments.version,
        "notes": [line for line in arguments.notes.read_text(encoding="utf-8").splitlines() if line.strip()],
        "launcher": {"version": arguments.launcher_version, **describe_asset(launcher_path, arguments.base_url)},
        "packages": packages,
    }
    manifest_text = json.dumps(manifest, ensure_ascii=False, indent=2)
    (arguments.output / MANIFEST_NAME).write_text(manifest_text, encoding="utf-8")


if __name__ == "__main__":
    main()
