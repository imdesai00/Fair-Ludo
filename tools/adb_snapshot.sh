#!/usr/bin/env bash
# Prints memory, battery temperature and device facts for a running build. Run it a few minutes into play.
#   tools/adb_snapshot.sh com.yourname.fairludo
set -euo pipefail
PKG="${1:?usage: adb_snapshot.sh <package-name>}"

echo "== device =="
adb shell getprop ro.product.model
adb shell getprop ro.build.version.release
adb shell getprop ro.build.version.sdk
echo
echo "== memory (PSS summary) =="
adb shell dumpsys meminfo "$PKG" | sed -n '1,40p'
echo
echo "== battery / thermal =="
adb shell dumpsys battery | grep -E "temperature|level|status"
adb shell dumpsys thermalservice 2>/dev/null | grep -E "Thermal Status|mStatus" | head -3 || true
echo
echo "== in-game performance log lines (last 20) =="
adb logcat -d -s Unity | grep LUDO_PERF | tail -20 || echo "(none - turn on Settings > Advanced > Performance overlay first)"
