#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
test -x "$GODOT"
test -f "$KEYSTORE"
test -n "$KSPASS"
bash Authoring/check.sh
rm -f out/unsigned.apk
(cd Phone && "$GODOT" --headless --export-release Android "$PWD/../out/unsigned.apk") >out/export.log 2>&1
test -s out/unsigned.apk
if grep -E 'ERROR:|Exception:' out/export.log |grep -v 'export/android/shutdown_adb_on_exit';then exit 1;fi
bash Authoring/sign.sh
