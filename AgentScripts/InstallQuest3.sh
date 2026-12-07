#!/bin/zsh
set -euo pipefail

# Run after connecting the headset and accepting USB debugging in Quest 3.
task_root="${0:A:h:h}"
quest_apk="$task_root/Builds/Quest3/Babel_Quest3.apk"
quest_adb="/Applications/Unity/Hub/Editor/6000.6.7f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb"
if [[ ! -f "$quest_apk" ]]; then
  print -u2 "找不到 APK：$quest_apk"
  exit 1
fi
if [[ ! -x "$quest_adb" ]]; then
  print -u2 "找不到 Unity Android SDK 的 adb。"
  exit 1
fi
quest_devices=("${(@f)$("$quest_adb" devices | awk 'NR>1 && $2=="device" {print $1}')}")
quest_devices=("${(@)quest_devices:#}")
if (( ${#quest_devices} != 1 )); then
  "$quest_adb" devices -l
  print -u2 "請只連接一台 Quest 3，並在頭盔內允許 USB 偵錯。"
  exit 1
fi
quest_serial="$quest_devices[1]"
quest_model="$("$quest_adb" -s "$quest_serial" shell getprop ro.product.model | tr -d '\r')"
if [[ "$quest_model" != "Quest 3" ]]; then
  print -u2 "連接裝置為 $quest_model；此安裝腳本只接受 Quest 3。"
  exit 1
fi
"$quest_adb" -s "$quest_serial" install -r "$quest_apk"
print "安裝完成。請在 Quest 3 的應用程式／不明來源中啟動專案。"
