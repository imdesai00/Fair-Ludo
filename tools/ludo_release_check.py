#!/usr/bin/env python3
"""Inspects a built Android App Bundle (.aab) or APK and checks it against the Ludo release requirements.

    python3 tools/ludo_release_check.py Builds/Android/Ludo-1.0.0.aab

Needs (for the manifest checks) either `bundletool` (for .aab) or `aapt2` (for .apk) on PATH,
or BUNDLETOOL_JAR / ANDROID_HOME set. Without them the manifest checks are reported as SKIPPED
and the exit code is 3 - an incomplete check is never reported as a pass.

Exit codes: 0 all checks passed, 1 at least one FAIL, 3 no FAIL but some checks could not run.
"""
import glob
import os
import re
import shutil
import struct
import subprocess
import sys
import xml.etree.ElementTree as ET
import zipfile

PASS, FAIL, WARN, SKIP = "PASS", "FAIL", "WARN", "SKIP"

MIN_SDK_REQUIRED = 26
TARGET_SDK_REQUIRED = 36          # Google Play: new apps and updates must target API 36 (from 2026-08-31, extendable to 2026-11-01)
SIZE_LIMIT_BYTES = 150 * 1024 * 1024
SIZE_WARN_BYTES = 120 * 1024 * 1024
PAGE_16K = 16384
ALLOWED_PERMISSIONS = {"android.permission.VIBRATE"}
FORBIDDEN_PERMISSIONS = {"android.permission.INTERNET", "android.permission.ACCESS_NETWORK_STATE"}
ANDROID_NS = "{http://schemas.android.com/apk/res/android}"


# --------------------------------------------------------------------------- parsing

def parse_badging(text):
    """Parse `aapt2 dump badging` output."""
    info = {"permissions": set(), "abis": set(), "debuggable": False}
    m = re.search(r"package: name='([^']*)' versionCode='([^']*)' versionName='([^']*)'", text)
    if m:
        info["package"], info["versionCode"], info["versionName"] = m.group(1), m.group(2), m.group(3)
    m = re.search(r"^sdkVersion:'(\d+)'", text, re.M)
    if m:
        info["minSdk"] = int(m.group(1))
    m = re.search(r"^targetSdkVersion:'(\d+)'", text, re.M)
    if m:
        info["targetSdk"] = int(m.group(1))
    info["permissions"] = set(re.findall(r"^uses-permission(?:-sdk-\d+)?: name='([^']*)'", text, re.M))
    m = re.search(r"^native-code: (.*)$", text, re.M)
    if m:
        info["abis"] = set(re.findall(r"'([^']*)'", m.group(1)))
    info["debuggable"] = bool(re.search(r"^application-debuggable", text, re.M))
    return info


def parse_manifest_xml(xml_text):
    """Parse `bundletool dump manifest` output (plain XML)."""
    root = ET.fromstring(xml_text)
    info = {"permissions": set(), "abis": set(), "debuggable": False, "package": root.get("package")}
    vc = root.get(ANDROID_NS + "versionCode")
    if vc:
        info["versionCode"] = vc
    vn = root.get(ANDROID_NS + "versionName")
    if vn:
        info["versionName"] = vn
    sdk = root.find("uses-sdk")
    if sdk is not None:
        if sdk.get(ANDROID_NS + "minSdkVersion"):
            info["minSdk"] = int(sdk.get(ANDROID_NS + "minSdkVersion"))
        if sdk.get(ANDROID_NS + "targetSdkVersion"):
            info["targetSdk"] = int(sdk.get(ANDROID_NS + "targetSdkVersion"))
    for p in root.findall("uses-permission") + root.findall("uses-permission-sdk-23"):
        name = p.get(ANDROID_NS + "name")
        if name:
            info["permissions"].add(name)
    app = root.find("application")
    if app is not None and app.get(ANDROID_NS + "debuggable") == "true":
        info["debuggable"] = True
    return info


def elf_load_alignments(data):
    """p_align of every PT_LOAD segment in a 64-bit little-endian ELF, or None if `data` is not such an ELF."""
    if len(data) < 64 or data[:4] != b"\x7fELF" or data[4] != 2 or data[5] != 1:
        return None
    phoff = struct.unpack_from("<Q", data, 0x20)[0]
    phentsize, phnum = struct.unpack_from("<HH", data, 0x36)
    aligns = []
    for i in range(phnum):
        off = phoff + i * phentsize
        if off + 56 > len(data):
            return None
        p_type = struct.unpack_from("<I", data, off)[0]
        if p_type == 1:  # PT_LOAD
            aligns.append(struct.unpack_from("<Q", data, off + 48)[0])
    return aligns


def inspect_zip(path):
    """Zip-only facts: ABIs present and 16 KB alignment of arm64 native libraries."""
    abis, bad_libs, checked = set(), [], 0
    with zipfile.ZipFile(path) as z:
        for entry in z.infolist():
            m = re.search(r"(?:^|/)lib/([^/]+)/[^/]+\.so$", entry.filename)
            if not m:
                continue
            abi = m.group(1)
            abis.add(abi)
            if abi != "arm64-v8a":
                continue
            aligns = elf_load_alignments(z.read(entry))
            checked += 1
            if aligns is None or any(a % PAGE_16K != 0 for a in aligns):
                bad_libs.append((entry.filename, aligns))
    return {"abis": abis, "bad_libs": bad_libs, "libs_checked": checked}


# --------------------------------------------------------------------------- evaluation

def evaluate(manifest, zipinfo, size_bytes, is_release=True):
    """Return a list of (status, check, detail). `manifest` may be None when no tool could read it."""
    r = []

    # size
    mb = size_bytes / (1024 * 1024)
    if size_bytes > SIZE_LIMIT_BYTES:
        r.append((FAIL, "size", f"{mb:.1f} MB exceeds the 150 MB budget"))
    elif size_bytes > SIZE_WARN_BYTES:
        r.append((WARN, "size", f"{mb:.1f} MB is within 30 MB of the 150 MB budget"))
    else:
        r.append((PASS, "size", f"{mb:.1f} MB (budget 150 MB)"))

    # abi
    abis = zipinfo["abis"]
    if not abis:
        r.append((FAIL, "abi", "no native libraries found - is this an IL2CPP arm64 build?"))
    elif abis == {"arm64-v8a"}:
        r.append((PASS, "abi", "arm64-v8a only"))
    else:
        r.append((FAIL, "abi", "unexpected ABIs: " + ", ".join(sorted(abis - {"arm64-v8a"}))))

    # 16 KB page size
    if zipinfo["libs_checked"] == 0:
        r.append((FAIL, "16kb", "no arm64 libraries to check"))
    elif zipinfo["bad_libs"]:
        names = ", ".join(os.path.basename(n) for n, _ in zipinfo["bad_libs"])
        r.append((FAIL, "16kb", f"ELF LOAD segments not 16 KB aligned: {names} (update Unity to a current patch, NDK r28+)"))
    else:
        r.append((PASS, "16kb", f"all {zipinfo['libs_checked']} arm64 libraries have 16 KB-aligned LOAD segments"))

    if manifest is None:
        for name in ("target-sdk", "min-sdk", "permissions", "debuggable"):
            r.append((SKIP, name, "manifest could not be read (install bundletool / aapt2)"))
        return r

    t = manifest.get("targetSdk")
    if t is None:
        r.append((FAIL, "target-sdk", "targetSdkVersion not found"))
    elif t < TARGET_SDK_REQUIRED:
        r.append((FAIL, "target-sdk", f"targets API {t}; Google Play requires {TARGET_SDK_REQUIRED}+"))
    else:
        r.append((PASS, "target-sdk", f"targets API {t}"))

    m = manifest.get("minSdk")
    if m is None:
        r.append((FAIL, "min-sdk", "minSdkVersion not found"))
    elif m != MIN_SDK_REQUIRED:
        r.append((FAIL, "min-sdk", f"minSdk is {m}, expected {MIN_SDK_REQUIRED}"))
    else:
        r.append((PASS, "min-sdk", f"minSdk {m}"))

    perms = manifest["permissions"]
    forbidden = sorted(perms & FORBIDDEN_PERMISSIONS)
    extra = sorted(perms - ALLOWED_PERMISSIONS - FORBIDDEN_PERMISSIONS)
    if forbidden:
        r.append((FAIL, "permissions", "offline game requests network permission: " + ", ".join(forbidden)))
    elif extra:
        r.append((WARN, "permissions", "unexpected permissions: " + ", ".join(extra)))
    else:
        r.append((PASS, "permissions", "no network permissions; only " + (", ".join(sorted(perms)) or "none")))
    if "android.permission.VIBRATE" not in perms:
        r.append((WARN, "vibrate", "VIBRATE missing: haptics will silently do nothing"))

    if manifest["debuggable"]:
        r.append((FAIL if is_release else WARN, "debuggable", "build is debuggable"))
    else:
        r.append((PASS, "debuggable", "not debuggable"))
    return r


def overall_exit_code(results):
    if any(s == FAIL for s, _, _ in results):
        return 1
    if any(s == SKIP for s, _, _ in results):
        return 3
    return 0


# --------------------------------------------------------------------------- tooling

def _find_tool(name, env_hint=None):
    found = shutil.which(name)
    if found:
        return [found]
    if name == "bundletool" and os.environ.get("BUNDLETOOL_JAR"):
        return ["java", "-jar", os.environ["BUNDLETOOL_JAR"]]
    home = os.environ.get("ANDROID_HOME") or os.environ.get("ANDROID_SDK_ROOT")
    if name == "aapt2" and home:
        cands = sorted(glob.glob(os.path.join(home, "build-tools", "*", "aapt2")))
        if cands:
            return [cands[-1]]
    return None


def read_manifest(path):
    if path.endswith(".aab"):
        tool = _find_tool("bundletool")
        if not tool:
            return None
        out = subprocess.run(tool + ["dump", "manifest", "--bundle=" + path], capture_output=True, text=True)
        return parse_manifest_xml(out.stdout) if out.returncode == 0 and out.stdout.strip() else None
    tool = _find_tool("aapt2")
    if not tool:
        return None
    out = subprocess.run(tool + ["dump", "badging", path], capture_output=True, text=True)
    return parse_badging(out.stdout) if out.returncode == 0 else None


def main(argv):
    if len(argv) != 2 or argv[1] in ("-h", "--help"):
        print(__doc__)
        return 2
    path = argv[1]
    if not os.path.isfile(path):
        print("File not found:", path)
        return 2

    results = evaluate(read_manifest(path), inspect_zip(path), os.path.getsize(path), is_release=True)
    width = max(len(c) for _, c, _ in results)
    print(f"Release check: {path}")
    for status, check, detail in results:
        print(f"  [{status:4}] {check:<{width}}  {detail}")
    code = overall_exit_code(results)
    print({0: "RESULT: all checks passed.", 1: "RESULT: FAILED.", 3: "RESULT: INCOMPLETE - some checks could not run (not a pass)."}[code])
    return code


if __name__ == "__main__":
    sys.exit(main(sys.argv))
