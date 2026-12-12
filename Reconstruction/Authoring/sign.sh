#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
test -f "$KEYSTORE"
python3 Authoring/package.py out/unsigned.apk out/aligned.apk
apksigner sign --min-sdk-version 24 --v2-signing-enabled true --v3-signing-enabled true --ks "$KEYSTORE" --ks-key-alias iron --ks-pass env:KSPASS --v4-signing-enabled false --out IronSovereign.apk out/aligned.apk
apksigner verify --min-sdk-version 24 --verbose --print-certs IronSovereign.apk >out/certificate.txt
grep 'Verified using v2 scheme.*true' out/certificate.txt
zipalign -c -v 4 IronSovereign.apk >out/align.txt
aapt dump badging IronSovereign.apk >out/badging.txt
aapt dump xmltree IronSovereign.apk AndroidManifest.xml >out/manifest.txt
python3 Authoring/elf.py IronSovereign.apk >out/elf.txt
grep -F "package: name='com.ironsovereign.reconstruction'" out/badging.txt
grep -F "sdkVersion:'29'" out/badging.txt
grep -F "targetSdkVersion:'36'" out/badging.txt
grep -F "native-code: 'arm64-v8a'" out/badging.txt
if grep -E 'android.permission.INTERNET|application-debuggable' out/badging.txt;then exit 1;fi
sha256sum IronSovereign.apk |tee out/SHA256SUMS
grep -F "versionCode='10' versionName='0.6.0'" out/badging.txt
grep 'Verified using v3 scheme.*true' out/certificate.txt
python3 Authoring/inspect_apk.py IronSovereign.apk | tee out/contents.txt
