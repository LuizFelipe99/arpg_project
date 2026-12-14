#!/bin/bash
set -uo pipefail

DOTNET_CHANNEL="10.0"
GODOT_VERSION="4.7.2"
GODOT_NAME="Godot_v${GODOT_VERSION}-stable_mono_linux_x86_64"
GODOT_URL="https://github.com/godotengine/godot-builds/releases/download/${GODOT_VERSION}-stable/${GODOT_NAME}.zip"
TOOLS_DIR="${HOME}/.arpg-tools"
BIN_DIR="/usr/local/bin"

[ "$(uname -s)" = "Linux" ] || exit 0

link_tool() {
  local target="$1"
  local name="$2"
  if [ -w "$BIN_DIR" ]; then
    ln -sf "$target" "$BIN_DIR/$name"
    return
  fi

  if [ -n "${CLAUDE_ENV_FILE:-}" ]; then
    echo "export PATH=\"$(dirname "$target"):\$PATH\"" >> "$CLAUDE_ENV_FILE"
  fi
}

install_dotnet() {
  if command -v dotnet >/dev/null 2>&1 && dotnet --list-sdks | grep -q "^${DOTNET_CHANNEL}"; then
    return
  fi

  echo "Instalando o .NET SDK ${DOTNET_CHANNEL}..."
  curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh || return 1
  bash /tmp/dotnet-install.sh --channel "$DOTNET_CHANNEL" --install-dir "$TOOLS_DIR/dotnet" || return 1
  link_tool "$TOOLS_DIR/dotnet/dotnet" dotnet
}

install_godot() {
  if command -v godot >/dev/null 2>&1; then
    return
  fi

  echo "Instalando o Godot ${GODOT_VERSION} .NET..."
  mkdir -p "$TOOLS_DIR"
  curl -fsSL "$GODOT_URL" -o /tmp/godot.zip || return 1
  unzip -qo /tmp/godot.zip -d "$TOOLS_DIR" || return 1
  link_tool "$TOOLS_DIR/$GODOT_NAME/Godot_v${GODOT_VERSION}-stable_mono_linux.x86_64" godot
}

restore_packages() {
  local project_dir="${CLAUDE_PROJECT_DIR:-$(pwd)}"
  [ -f "$project_dir/ArpgBase.sln" ] || return 0
  dotnet restore "$project_dir/ArpgBase.sln" >/dev/null || return 1
}

install_dotnet || echo "Aviso: o .NET SDK não foi instalado."
install_godot || echo "Aviso: o Godot não foi instalado; a importação não poderá ser testada."
restore_packages || echo "Aviso: os pacotes NuGet não foram restaurados."
exit 0
