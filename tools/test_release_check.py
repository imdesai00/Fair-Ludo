import os
import struct
import sys
import tempfile
import unittest
import zipfile

sys.path.insert(0, os.path.dirname(__file__))
import ludo_release_check as rc

BADGING_OK = """package: name='com.example.fairludo' versionCode='7' versionName='1.0.3' platformBuildVersionName='16'
sdkVersion:'26'
targetSdkVersion:'36'
uses-permission: name='android.permission.VIBRATE'
application-label:'Fair Ludo'
native-code: 'arm64-v8a'
"""

BADGING_BAD = """package: name='com.example.fairludo' versionCode='7' versionName='1.0.3'
sdkVersion:'24'
targetSdkVersion:'34'
uses-permission: name='android.permission.INTERNET'
uses-permission: name='android.permission.ACCESS_NETWORK_STATE'
uses-permission: name='android.permission.CAMERA'
application-debuggable
native-code: 'arm64-v8a' 'armeabi-v7a'
"""

MANIFEST_XML = """<?xml version="1.0" encoding="utf-8"?>
<manifest xmlns:android="http://schemas.android.com/apk/res/android" android:versionCode="3" android:versionName="1.0" package="com.example.fairludo">
  <uses-sdk android:minSdkVersion="26" android:targetSdkVersion="36" />
  <uses-permission android:name="android.permission.VIBRATE" />
  <application android:debuggable="false" android:label="Ludo" />
</manifest>"""


def elf64(aligns, magic=b"\x7fELF"):
    """Minimal 64-bit little-endian ELF with one PT_LOAD per alignment."""
    phnum = len(aligns)
    header = bytearray(64)
    header[0:4] = magic
    header[4] = 2; header[5] = 1; header[6] = 1
    struct.pack_into("<Q", header, 0x20, 64)
    struct.pack_into("<HH", header, 0x36, 56, phnum)
    body = bytearray()
    for a in aligns:
        ph = bytearray(56)
        struct.pack_into("<I", ph, 0, 1)
        struct.pack_into("<Q", ph, 48, a)
        body += ph
    return bytes(header + body)


def make_zip(entries):
    f = tempfile.NamedTemporaryFile(suffix=".aab", delete=False)
    f.close()
    with zipfile.ZipFile(f.name, "w") as z:
        for name, data in entries.items():
            z.writestr(name, data)
    return f.name


def status_of(results, check):
    return [s for s, c, _ in results if c == check][0]


class ParsingTests(unittest.TestCase):
    def test_badging_good(self):
        i = rc.parse_badging(BADGING_OK)
        self.assertEqual(i["package"], "com.example.fairludo")
        self.assertEqual((i["minSdk"], i["targetSdk"]), (26, 36))
        self.assertEqual(i["permissions"], {"android.permission.VIBRATE"})
        self.assertEqual(i["abis"], {"arm64-v8a"})
        self.assertFalse(i["debuggable"])

    def test_badging_bad(self):
        i = rc.parse_badging(BADGING_BAD)
        self.assertTrue(i["debuggable"])
        self.assertIn("android.permission.INTERNET", i["permissions"])
        self.assertEqual(i["abis"], {"arm64-v8a", "armeabi-v7a"})

    def test_manifest_xml(self):
        i = rc.parse_manifest_xml(MANIFEST_XML)
        self.assertEqual((i["minSdk"], i["targetSdk"]), (26, 36))
        self.assertEqual(i["permissions"], {"android.permission.VIBRATE"})
        self.assertFalse(i["debuggable"])
        self.assertEqual(i["versionCode"], "3")


class ElfTests(unittest.TestCase):
    def test_aligned(self):
        self.assertEqual(rc.elf_load_alignments(elf64([16384, 65536])), [16384, 65536])

    def test_unaligned(self):
        self.assertEqual(rc.elf_load_alignments(elf64([4096])), [4096])

    def test_not_elf(self):
        self.assertIsNone(rc.elf_load_alignments(b"hello world" * 20))
        self.assertIsNone(rc.elf_load_alignments(elf64([16384], magic=b"NOPE")))
        self.assertIsNone(rc.elf_load_alignments(b"\x7fELF"))


class ZipTests(unittest.TestCase):
    def test_good_bundle(self):
        p = make_zip({"base/lib/arm64-v8a/libunity.so": elf64([16384]), "base/lib/arm64-v8a/libil2cpp.so": elf64([65536]), "base/manifest/AndroidManifest.xml": b"x"})
        z = rc.inspect_zip(p)
        self.assertEqual(z["abis"], {"arm64-v8a"})
        self.assertEqual(z["libs_checked"], 2)
        self.assertEqual(z["bad_libs"], [])

    def test_detects_4k_library_and_extra_abi(self):
        p = make_zip({"base/lib/arm64-v8a/libunity.so": elf64([4096]), "base/lib/armeabi-v7a/libunity.so": elf64([4096])})
        z = rc.inspect_zip(p)
        self.assertEqual(z["abis"], {"arm64-v8a", "armeabi-v7a"})
        self.assertEqual(len(z["bad_libs"]), 1)


class EvaluateTests(unittest.TestCase):
    GOOD_ZIP = {"abis": {"arm64-v8a"}, "bad_libs": [], "libs_checked": 3}
    MB = 1024 * 1024

    def good_manifest(self):
        return rc.parse_badging(BADGING_OK)

    def test_everything_good_passes(self):
        r = rc.evaluate(self.good_manifest(), self.GOOD_ZIP, 40 * self.MB)
        self.assertEqual(rc.overall_exit_code(r), 0, r)
        self.assertTrue(all(s in (rc.PASS,) for s, _, _ in r))

    def test_wrong_target_sdk_fails(self):
        m = self.good_manifest(); m["targetSdk"] = 35
        r = rc.evaluate(m, self.GOOD_ZIP, 40 * self.MB)
        self.assertEqual(status_of(r, "target-sdk"), rc.FAIL)
        self.assertEqual(rc.overall_exit_code(r), 1)

    def test_wrong_min_sdk_fails(self):
        m = self.good_manifest(); m["minSdk"] = 24
        self.assertEqual(status_of(rc.evaluate(m, self.GOOD_ZIP, 1), "min-sdk"), rc.FAIL)

    def test_internet_permission_fails_offline_promise(self):
        m = self.good_manifest(); m["permissions"] = {"android.permission.INTERNET", "android.permission.VIBRATE"}
        r = rc.evaluate(m, self.GOOD_ZIP, 1)
        self.assertEqual(status_of(r, "permissions"), rc.FAIL)
        self.assertIn("INTERNET", [d for _, c, d in r if c == "permissions"][0])

    def test_unexpected_permission_warns(self):
        m = self.good_manifest(); m["permissions"] = {"android.permission.VIBRATE", "android.permission.CAMERA"}
        self.assertEqual(status_of(rc.evaluate(m, self.GOOD_ZIP, 1), "permissions"), rc.WARN)

    def test_missing_vibrate_warns(self):
        m = self.good_manifest(); m["permissions"] = set()
        r = rc.evaluate(m, self.GOOD_ZIP, 1)
        self.assertEqual(status_of(r, "vibrate"), rc.WARN)
        self.assertEqual(rc.overall_exit_code(r), 0)

    def test_debuggable_release_fails(self):
        m = self.good_manifest(); m["debuggable"] = True
        self.assertEqual(status_of(rc.evaluate(m, self.GOOD_ZIP, 1), "debuggable"), rc.FAIL)
        self.assertEqual(status_of(rc.evaluate(m, self.GOOD_ZIP, 1, is_release=False), "debuggable"), rc.WARN)

    def test_size_budget(self):
        self.assertEqual(status_of(rc.evaluate(self.good_manifest(), self.GOOD_ZIP, 151 * self.MB), "size"), rc.FAIL)
        self.assertEqual(status_of(rc.evaluate(self.good_manifest(), self.GOOD_ZIP, 130 * self.MB), "size"), rc.WARN)
        self.assertEqual(status_of(rc.evaluate(self.good_manifest(), self.GOOD_ZIP, 150 * self.MB), "size"), rc.WARN)

    def test_extra_abi_and_no_libs_fail(self):
        z = {"abis": {"arm64-v8a", "x86_64"}, "bad_libs": [], "libs_checked": 1}
        self.assertEqual(status_of(rc.evaluate(self.good_manifest(), z, 1), "abi"), rc.FAIL)
        z = {"abis": set(), "bad_libs": [], "libs_checked": 0}
        r = rc.evaluate(self.good_manifest(), z, 1)
        self.assertEqual(status_of(r, "abi"), rc.FAIL)
        self.assertEqual(status_of(r, "16kb"), rc.FAIL)

    def test_unaligned_library_fails_16kb(self):
        z = {"abis": {"arm64-v8a"}, "bad_libs": [("base/lib/arm64-v8a/libil2cpp.so", [4096])], "libs_checked": 2}
        r = rc.evaluate(self.good_manifest(), z, 1)
        self.assertEqual(status_of(r, "16kb"), rc.FAIL)
        self.assertIn("libil2cpp.so", [d for _, c, d in r if c == "16kb"][0])

    def test_unreadable_manifest_is_incomplete_never_a_pass(self):
        r = rc.evaluate(None, self.GOOD_ZIP, 40 * self.MB)
        self.assertEqual(status_of(r, "permissions"), rc.SKIP)
        self.assertEqual(rc.overall_exit_code(r), 3)

    def test_a_failure_outranks_incomplete(self):
        r = rc.evaluate(None, {"abis": {"x86"}, "bad_libs": [], "libs_checked": 1}, 1)
        self.assertEqual(rc.overall_exit_code(r), 1)

    def test_bad_badging_collects_every_problem(self):
        r = rc.evaluate(rc.parse_badging(BADGING_BAD), self.GOOD_ZIP, 1)
        bad = {c for s, c, _ in r if s == rc.FAIL}
        self.assertTrue({"target-sdk", "min-sdk", "permissions", "debuggable"} <= bad, bad)


class CliTests(unittest.TestCase):
    def test_end_to_end_without_tools_is_incomplete(self):
        p = make_zip({"base/lib/arm64-v8a/libunity.so": elf64([16384])})
        old = os.environ.get("PATH")
        os.environ["PATH"] = ""
        os.environ.pop("BUNDLETOOL_JAR", None); os.environ.pop("ANDROID_HOME", None); os.environ.pop("ANDROID_SDK_ROOT", None)
        try:
            self.assertEqual(rc.main(["x", p]), 3)
        finally:
            os.environ["PATH"] = old

    def test_missing_file_and_usage(self):
        self.assertEqual(rc.main(["x", "/nonexistent.aab"]), 2)
        self.assertEqual(rc.main(["x"]), 2)


if __name__ == "__main__":
    unittest.main()
