#!/bin/bash
# Builds an installable, release-signed APK to send to friends (no test hook).
#   Tools/build_share_apk.sh   →   Builds/DontTouchTheRed-<version>.apk
exec "$(dirname "$0")/build_release.sh" apk
