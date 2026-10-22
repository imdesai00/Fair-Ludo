# Releasing to Google Play

Everything here is a procedure for **your** machine - I cannot build, sign or upload from this environment.
What I did provide: a build script that applies the right settings, and a checker that inspects the built bundle and
fails loudly when something is wrong. **Never upload a bundle that has not passed the checker.**

## 0. What Google Play requires right now (as of 2026-10)

* **Target API 36 (Android 16)** for all new apps and updates. The deadline was 2026-08-31, extendable to 2026-11-01 if you filed the extension request. After that date there is no extension. ([Android developer docs](https://developer.android.com/google/play/requirements/target-sdk), [Play Console help](https://support.google.com/googleplay/android-developer/answer/11926878))
* **16 KB memory page support** for native libraries (apps targeting Android 15+). With Unity this depends on the **Unity patch version** (Unity says 6000.0.38f1 or later) and on the NDK/Gradle it bundles; there is no PlayerSettings switch. Some 6000.3 builds were reported failing alignment, so the checker verifies the actual ELF segments of your build and an **internal-test upload is the final proof**. ([Unity discussions](https://discussions.unity.com/t/info-unity-engine-support-for-16-kb-memory-page-sizes-android-15/1589588), [Unity requirements](https://docs.unity.com/en-us/engine/6000.0/manual/platform-specific/android/introducing/requirements-and-compatibility))
* **Android App Bundle (.aab)**, not APK, for new apps; **Play App Signing** is mandatory for new apps (you sign uploads with an *upload key*; Google holds the real app-signing key).

Policies change. Re-read the two Google pages above on the day you publish.

## 1. One-time setup

1. **Unity**: install the **latest Unity 6 patch** (not an old one) via Unity Hub with *Android Build Support* including **OpenJDK** and **Android SDK & NDK Tools**.
2. **SDK platform 36**: in Unity *Preferences > External Tools* the Android SDK path points at an SDK that contains `platforms/android-36` (Unity Hub's bundled SDK may need the platform added via Android Studio's SDK Manager or `sdkmanager "platforms;android-36"`). *Target API Level* stays **Automatic (highest installed)**; the checker confirms 36.
3. **Package name**: choose it now, e.g. `com.yourname.fairludo`. It is **permanent** once published and must be unique on Play.
4. **bundletool** (for testing the .aab and for the checker's manifest read): `brew install bundletool` / download `bundletool-all.jar` from GitHub and set `BUNDLETOOL_JAR=/path/to/bundletool-all.jar`. Also put `aapt2` on PATH if you want to check APKs (it ships in Android SDK `build-tools`).

## 2. Create the upload keystore (once, keep it forever)

```bash
keytool -genkeypair -v -keystore ludo-upload.keystore -alias ludo-upload \
        -keyalg RSA -keysize 2048 -validity 10000
```

* Pick strong passwords; **write them into your password manager now**.
* **Back the keystore up in at least two places** (it is deliberately git-ignored). With Play App Signing, losing the upload key is recoverable through a Play support request, but it costs days. Without a backup of a *non*-Play-signed key (e.g. if you ever opt out) it is unrecoverable.
* Never commit it, never paste its password into a chat or issue. `.gitignore` already blocks `*.keystore`, `*.jks`, `keystore.properties`.

## 3. Build

Set the secrets for this shell only (they are read by `LudoBuild`, never stored in the project):

```bash
export LUDO_APP_ID=com.yourname.fairludo
export LUDO_KEYSTORE_PATH=/absolute/path/ludo-upload.keystore
export LUDO_KEYSTORE_PASS=...        # from your password manager
export LUDO_KEY_ALIAS=ludo-upload
export LUDO_KEY_PASS=...
export LUDO_VERSION_NAME=1.0.0        # optional; versionCode auto-increments unless you set LUDO_VERSION_CODE
```

Start Unity **from that shell** (so it inherits the variables), then **Ludo > Build**:

1. *Apply Android release settings* (IL2CPP, ARM64 only, min API 26, portrait, strip engine code, size-optimised IL2CPP, no INTERNET permission, no splash).
2. *Validate settings* (lists anything still wrong: placeholder package name, missing keystore variable, ...).
3. *Android RELEASE bundle (.aab, signed)* -> `Builds/Android/Ludo-<version>-<code>.aab`.

Headless / CI: `Unity -batchmode -quit -projectPath . -executeMethod Ludo.EditorTools.LudoBuild.BuildReleaseCli`.

## 4. Check it (mandatory)

```bash
python3 tools/ludo_release_check.py Builds/Android/Ludo-1.0.0-1.aab
```

It must end with **`RESULT: all checks passed.`** It verifies: size <= 150 MB, arm64-v8a only, every arm64 `.so` has 16 KB-aligned segments, min API 26, target API >= 36, **no INTERNET / ACCESS_NETWORK_STATE**, VIBRATE present, not debuggable.
`RESULT: INCOMPLETE` (exit 3) means bundletool/aapt2 was not found and the manifest could not be read: that is **not** a pass.

## 5. Test the exact bundle on your phone before uploading

```bash
bundletool build-apks --bundle=Builds/Android/Ludo-1.0.0-1.aab --output=ludo.apks --connected-device \
    --ks=$LUDO_KEYSTORE_PATH --ks-key-alias=$LUDO_KEY_ALIAS --ks-pass=pass:$LUDO_KEYSTORE_PASS --key-pass=pass:$LUDO_KEY_PASS
bundletool install-apks --apks=ludo.apks
```

Then run the on-device checklist in `docs/STEP8_RELEASE.md` against **this** build, not the editor.

## 6. Play Console

1. Create the app; upload the .aab to **Internal testing** first (fast, up to 100 testers); install via the opt-in link on a real phone.
2. Fill the required forms honestly for this app:
   * **Data safety**: no data collected, none shared (no accounts, no network, no analytics SDK). The app stores its save file on-device only.
   * **Ads**: contains no ads. **In-app purchases**: none.
   * **Content rating** questionnaire (IARC): a dice board game with cartoon "bonk" captures and no real violence, gambling or chat.
   * **Target audience**: decide deliberately; targeting under-13s triggers the Families policy requirements.
   * **Privacy policy URL**: Play asks for one on the store listing; a one-paragraph static page saying "this app collects no data and works offline" is enough. (Check whether your account type requires it.)
3. **Pre-launch report** (Play runs the build on real devices): read the crashes and the "Performance" / accessibility findings.
4. New *personal* developer accounts may have to run a **closed test with a minimum number of testers for a minimum number of days** before production access is granted; the numbers have changed more than once, so read the current rule in Play Console.
5. Each upload needs a higher `versionCode` (the build script increments it for you).

## 7. When something goes wrong

| Symptom | Likely cause | Fix |
|---|---|---|
| Checker: `target-sdk` fails | API 36 platform not installed or an old Unity patch | Install `platforms;android-36`; update Unity; keep Target API = Automatic |
| Checker or Play: 16 KB alignment | Unity patch / NDK too old, or a native plugin | Update Unity to the latest 6 patch; remove third-party native plugins (this project has none) |
| Checker: INTERNET present | Something re-added it | Check `Assets/Plugins/Android/LudoPermissions.androidlib/AndroidManifest.xml` exists and *Internet Access* is not *Require* |
| Unity Profiler cannot attach in a development build | The same INTERNET removal | Use the in-game performance overlay instead, or temporarily delete the two `tools:node="remove"` lines for a profiling build only - **never ship that build** |
| Upload rejected: version code used | Same `versionCode` twice | Set `LUDO_VERSION_CODE` higher |
| Taps do nothing on device | *Active Input Handling* is "Input System Package (New)" only | Set it to **Both** |
| Everything white/flat | Toon shader fell back (banner on the main menu) | Open `Resources/LudoToon.shader` in the inspector and fix the reported error |
