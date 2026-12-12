#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
mkdir -p out
cd Phone
dotnet build -v:q
"$GODOT" --headless --editor --import >../out/import.log 2>&1
echo 'pcm.!default { type null }' >../out/asound.conf
ALSA_CONFIG_PATH="$PWD/../out/asound.conf" "$GODOT" --display-driver headless --audio-driver ALSA --quit-after 220 -- --smoke >../out/smoke.log 2>&1
grep -F 'SMOKE COMPLETE' ../out/smoke.log
if grep 'ERROR:' ../out/smoke.log;then exit 1;fi
