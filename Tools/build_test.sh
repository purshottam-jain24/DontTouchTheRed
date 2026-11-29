#!/bin/bash
# Builds the test APK (Google test ads, on-device test hook) and installs it on the connected phone.
#   Tools/build_test.sh
set -euo pipefail
PROJECT="$(cd "$(dirname "$0")/.." && pwd)"
UNITY="/Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents/MacOS/Unity"
ADB="/Applications/Unity/Hub/Editor/6000.6.11f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb"

mkdir -p "$PROJECT/Builds"
"$UNITY" -batchmode -quit -projectPath "$PROJECT" -buildTarget Android \
  -executeMethod DTTR.EditorTools.BuildScript.BuildTestApk -logFile "$PROJECT/Builds/build-test.log"
"$ADB" install -r "$PROJECT/Builds/DontTouchTheRed-test.apk"
