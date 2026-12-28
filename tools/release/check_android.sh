#!/usr/bin/env bash
set -euo pipefail

package_path="$1"
report_directory="$2"
package_name="com.arpgbase.game"

mkdir -p "$report_directory"
adb install "$package_path"
adb logcat -c
adb shell monkey -p "$package_name" -c android.intent.category.LAUNCHER 1
sleep 60
adb logcat -d > "$report_directory/log.txt"
adb exec-out screencap -p > "$report_directory/screen.png"
grep -iE "godot|dotnet|mono|AndroidRuntime" "$report_directory/log.txt" | tail -80
adb shell pidof "$package_name"
! grep -E "SCRIPT ERROR|USER ERROR|Unhandled exception|FATAL EXCEPTION" "$report_directory/log.txt"
