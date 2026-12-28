#!/usr/bin/env bash
set -euo pipefail

output_path="$1"
architecture="$2"
version_code="$3"
version_name="$4"

release_url="https://github.com/godotengine/godot/releases/download/${GODOT_VERSION}-stable"
templates_directory="$HOME/.local/share/godot/export_templates/${GODOT_VERSION}.stable.mono"
settings_directory="$HOME/.config/godot"
download_directory="$(mktemp -d)"

install_godot() {
  curl -sSfL -o "$download_directory/godot.zip" "$release_url/Godot_v${GODOT_VERSION}-stable_mono_linux_x86_64.zip"
  curl -sSfL -o "$download_directory/templates.zip" "$release_url/Godot_v${GODOT_VERSION}-stable_mono_export_templates.tpz"
  mkdir -p "$HOME/godot" "$templates_directory"
  unzip -q "$download_directory/godot.zip" -d "$HOME/godot"
  unzip -q -j "$download_directory/templates.zip" "templates/android_*.apk" templates/version.txt -d "$templates_directory"
}

write_editor_settings() {
  mkdir -p "$settings_directory"
  cat > "$settings_directory/editor_settings-${GODOT_VERSION%.*}.tres" <<SETTINGS
[gd_resource type="EditorSettings" format=3]

[resource]
export/android/java_sdk_path = "$JAVA_HOME_17_X64"
export/android/android_sdk_path = "$ANDROID_HOME"
SETTINGS
}

create_temporary_key() {
  export GODOT_ANDROID_KEYSTORE_RELEASE_PATH="$download_directory/temporary.keystore"
  export GODOT_ANDROID_KEYSTORE_RELEASE_USER="temporary"
  GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD="$(openssl rand -hex 16)"
  export GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD
  keytool -genkeypair -keyalg RSA -keysize 2048 -validity 30 -storetype pkcs12 -dname "CN=Teste" \
    -keystore "$GODOT_ANDROID_KEYSTORE_RELEASE_PATH" -alias "$GODOT_ANDROID_KEYSTORE_RELEASE_USER" \
    -storepass "$GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD" -keypass "$GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD"
}

prepare_project() {
  sed -i "s|^config/name=.*|&\nconfig/version=\"${version_name}\"|" project.godot
  sed -i "s|^version/code=.*|version/code=${version_code}|; s|^version/name=.*|version/name=\"${version_name}\"|" export_presets.cfg
  sed -i "s|^architectures/\(.*\)=.*|architectures/\1=false|; s|^architectures/${architecture}=.*|architectures/${architecture}=true|" export_presets.cfg
}

[ -d "$HOME/godot" ] || install_godot
write_editor_settings
[ -n "${GODOT_ANDROID_KEYSTORE_RELEASE_PATH:-}" ] || create_temporary_key
prepare_project

godot="$(find "$HOME/godot" -name '*_linux.x86_64' -type f)"
mkdir -p "$(dirname "$output_path")"
dotnet build ArpgBase.sln -warnaserror
"$godot" --headless --path . --import
"$godot" --headless --path . --export-release Android "$output_path"
test -f "$output_path"
