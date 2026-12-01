#!/bin/bash
# Builds the signed Android App Bundle (.aab) for Google Play.
#
#   Tools/build_release.sh
#
# The first run creates an upload key in ../release-keystore/ (outside the Unity project) with a
# random password saved next to it. BACK UP THAT FOLDER (e.g. a password manager or private cloud
# drive) and never share or commit it: every future update must be signed with the same key.
# With Play App Signing (the default), Google can reset a lost upload key, but it takes days.
set -euo pipefail

PROJECT="$(cd "$(dirname "$0")/.." && pwd)"
KEYDIR="$(cd "$PROJECT/.." && pwd)/release-keystore"
UNITY="/Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents/MacOS/Unity"
KEYTOOL="/Applications/Unity/Hub/Editor/6000.6.11f1/PlaybackEngines/AndroidPlayer/OpenJDK/bin/keytool"

mkdir -p "$KEYDIR"
chmod 700 "$KEYDIR"
KEYSTORE="$KEYDIR/upload.keystore"
PASSFILE="$KEYDIR/password.txt"

if [ ! -f "$KEYSTORE" ]; then
  echo "Creating upload key in $KEYDIR"
  (umask 077; openssl rand -base64 24 | tr -d '/+=' > "$PASSFILE")
  PASS="$(cat "$PASSFILE")"
  "$KEYTOOL" -genkeypair -v -keystore "$KEYSTORE" -alias upload -keyalg RSA -keysize 4096 \
    -validity 10000 -storepass "$PASS" -keypass "$PASS" \
    -dname "CN=Don't Touch the Red, O=Don't Touch the Red" >/dev/null
  chmod 600 "$KEYSTORE"
fi

export DTTR_KEYSTORE="$KEYSTORE"
export DTTR_KEYSTORE_PASS="$(cat "$PASSFILE")"
export DTTR_KEY_ALIAS="upload"
export DTTR_KEY_PASS="$DTTR_KEYSTORE_PASS"

mkdir -p "$PROJECT/Builds"
# Pass "apk" for an installable APK to share directly (Tools/build_share_apk.sh does this).
METHOD=BuildReleaseAab; EXT=aab
if [ "${1:-}" = "apk" ]; then METHOD=BuildReleaseApk; EXT=apk; fi
"$UNITY" -batchmode -quit -projectPath "$PROJECT" -buildTarget Android \
  -executeMethod DTTR.EditorTools.BuildScript.$METHOD -logFile "$PROJECT/Builds/build-release-$EXT.log"
echo "Built: $(ls "$PROJECT"/Builds/DontTouchTheRed-[0-9]*.$EXT)"
