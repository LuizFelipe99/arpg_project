#!/usr/bin/env bash
set -euo pipefail

package_path="$1"
report_directory="$2"
package_name="com.arpgbase.game"

mkdir -p "$report_directory"
adb install "$package_path"
adb logcat -c
adb shell am start -W -a android.intent.action.MAIN -c android.intent.category.LAUNCHER -p "$package_name"
sleep 240
adb logcat -d > "$report_directory/log.txt"
adb exec-out screencap -p > "$report_directory/screen.png"
grep -iE "godot|dotnet|AndroidRuntime|arpgbase|libc " "$report_directory/log.txt" | tail -200
adb shell pidof "$package_name"
! grep -E "SCRIPT ERROR|USER ERROR|Unhandled exception|FATAL EXCEPTION" "$report_directory/log.txt"
