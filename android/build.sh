#!/usr/bin/env bash
# Builds a signed APK that targets a CURRENT Android version (API 34) using only free/open-source tools:
# apt (aapt2, dx, zipalign, apksigner, openjdk) + the Android framework jar from Maven Central (org.robolectric:android-all).
# Usage: android/build.sh [output.apk]      Env: KEYSTORE / KS_PASS to sign with your own key (default: a throwaway debug key)
set -euo pipefail
cd "$(dirname "$0")"
OUT="${1:-build/LUDO.apk}"
SDK_JAR="${ANDROID_JAR:-$HOME/.cache/ludo/android-all-34.jar}"
BT=/usr/lib/android-sdk/build-tools/debian
MIN_SDK=26; TARGET_SDK=34; VERSION_CODE=6; VERSION_NAME=1.4.0

if [ ! -s "$SDK_JAR" ] || [ "$(stat -c%s "$SDK_JAR")" -lt 1000000 ]; then
  echo "downloading the Android 14 framework jar (once, ~130 MB)..."
  mkdir -p "$(dirname "$SDK_JAR")"
  for i in 1 2 3 4 5; do
    curl -fsS -m 900 -o "$SDK_JAR" "https://repo1.maven.org/maven2/org/robolectric/android-all/14-robolectric-10818077/android-all-14-robolectric-10818077.jar" && [ "$(stat -c%s "$SDK_JAR")" -gt 1000000 ] && break
    echo "retry $i"; sleep $((i * 10))
  done
fi

rm -rf build/classes build/stage build/res.zip build/unsigned.apk && mkdir -p build/classes build/stage/assets/www "$(dirname "$OUT")"

(cd ../web && npm ci --no-audit --no-fund >/dev/null && npm run build >/dev/null)
cp -r ../web/dist/* build/stage/assets/www/

javac --release 8 -Xlint:-options -cp "$SDK_JAR" -d build/classes src/com/offlineludo/*.java
DX="$(command -v dx || echo $BT/dx)"; "$DX" --dex --min-sdk-version=26 --output=build/stage/classes.dex build/classes

"$BT/aapt2" compile --dir res -o build/res.zip
"$BT/aapt2" link --auto-add-overlay -I "$SDK_JAR" --manifest AndroidManifest.xml -R build/res.zip -A build/stage/assets \
  --min-sdk-version $MIN_SDK --target-sdk-version $TARGET_SDK --version-code $VERSION_CODE --version-name $VERSION_NAME \
  --no-auto-version -o build/unsigned.apk
(cd build/stage && zip -q -j ../unsigned.apk classes.dex)

KS="${KEYSTORE:-build/debug.keystore}"; PASS="${KS_PASS:-android}"
[ -f "$KS" ] || keytool -genkeypair -keystore "$KS" -storepass "$PASS" -keypass "$PASS" -alias key -keyalg RSA -keysize 2048 -validity 10000 -dname "CN=LUDO Debug,O=Local" >/dev/null 2>&1
zipalign -f -p 4 build/unsigned.apk build/aligned.apk
apksigner sign --ks "$KS" --ks-pass "pass:$PASS" --key-pass "pass:$PASS" --out "$OUT" build/aligned.apk
apksigner verify --verbose "$OUT" | head -5
"$BT/aapt2" dump badging "$OUT" | grep -E "^(package|sdkVersion|targetSdkVersion|uses-permission|application-label:)" || true
ls -l "$OUT"
