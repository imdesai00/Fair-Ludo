#!/usr/bin/env bash
# Statistical test of the native dice generator (the exact class the APK ships).
set -euo pipefail
cd "$(dirname "$0")"
rm -rf build/dicetest && mkdir -p build/dicetest
javac --release 8 -Xlint:-options -d build/dicetest src/com/offlineludo/DiceRng.java test/DiceRngTest.java
java -cp build/dicetest DiceRngTest
