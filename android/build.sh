#!/usr/bin/env bash
# Builds a signed, installable APK using ONLY free/open-source tools (apt: aapt, dx, zipalign, apksigner, openjdk; npm: esbuild).
# Usage: android/build.sh [output.apk]      Env: KEYSTORE / KS_PASS to sign with your own key (default: a throwaway debug key)
set -euo pipefail
cd "$(dirname "$0")"
OUT="${1:-build/FairLudo.apk}"
JAR=/usr/lib/android-sdk/platforms/android-23/android.jar
[ -f "$JAR" ] || { echo "missing $JAR  (apt install android-sdk-platform-23)"; exit 1; }
rm -rf build/gen build/classes build/stage && mkdir -p build/gen build/classes build/stage/assets/www "$(dirname "$OUT")"

(cd ../web && npm ci --no-audit --no-fund >/dev/null && npm run build >/dev/null)
cp ../web/dist/* build/stage/assets/www/

javac --release 8 -Xlint:-options -cp "$JAR" -d build/classes src/com/fairludo/app/MainActivity.java
DX="$(command -v dx || echo /usr/lib/android-sdk/build-tools/debian//dx)"; "$DX" --dex --output=build/stage/classes.dex build/classes

aapt package -f -M AndroidManifest.xml -S res -I "$JAR" -A build/stage/assets -F build/unsigned.apk
(cd build/stage && aapt add ../unsigned.apk classes.dex >/dev/null)

KS="${KEYSTORE:-build/debug.keystore}"; PASS="${KS_PASS:-android}"
[ -f "$KS" ] || keytool -genkeypair -keystore "$KS" -storepass "$PASS" -keypass "$PASS" -alias key -keyalg RSA -keysize 2048 -validity 10000 -dname "CN=Fair Ludo Debug,O=Local" >/dev/null 2>&1
zipalign -f -p 4 build/unsigned.apk build/aligned.apk
apksigner sign --ks "$KS" --ks-pass "pass:$PASS" --key-pass "pass:$PASS" --out "$OUT" build/aligned.apk
apksigner verify --verbose "$OUT" | head -5
aapt dump badging "$OUT" | grep -E "^(package|sdkVersion|targetSdkVersion|uses-permission|application-label:)" 
ls -l "$OUT"
