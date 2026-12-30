"""Offline checks for the two archives produced by the tag workflow."""

from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch
import zipfile

from Tools import package_release as release


class ReleaseTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.stage = self.root / "stage"
        for folder in (release.CLIENT, release.SERVER):
            for name in ("LICENSE", "THIRD_PARTY_NOTICES.md", "SAIN.Preset.Shared.dll"):
                self.put(folder + name)
        self.put(release.CLIENT + "SAIN.dll")
        for name in ("SAINServerMod.dll", "SAIN.ServerInterop.dll",
                     "Data/NicknamePersonalities.json", "wwwroot/css/sain.css"):
            self.put(release.SERVER + name)

    def put(self, name):
        path = self.stage / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(path.name.encode())

    def archive(self, target):
        return release.package(self.stage, target, "5.0.0-rc4", self.root)

    def test_tag_and_manual_inputs(self):
        self.assertEqual(release.parse_version("v5.0.0-rc4"), "5.0.0-rc4")
        self.assertEqual(release.parse_version("v5.0.0-rc5.1"), "5.0.0-rc5.1")
        self.assertEqual(release.parse_version("5.0.0"), "5.0.0")
        for invalid in ("v5.0", "v5.0.0-rc4.spt5", "5.0.0-../other", "v5.0.0-rc4\n"):
            with self.subTest(version=invalid), self.assertRaises(ValueError):
                release.parse_version(invalid)

    @patch("Tools.package_release.subprocess.run")
    def test_version_and_reference_selection(self, run):
        for target, version, suffix in (("4.1", "5.0.0-rc4", "rc4"),
                                        ("5.0", "5.0.0-rc4", "rc4.spt5"),
                                        ("4.1", "5.0.0-rc5.1", "rc5.1"),
                                        ("5.0", "5.0.0-rc5.1", "rc5.1.spt5"),
                                        ("5.0", "5.0.0", "")):
            release.build(target, version, self.stage, self.root / "BigBrain.dll")
            command = run.call_args.args[0]
            self.assertIn(f"-p:SPTVersion={target}", command)
            self.assertIn(f"-p:VersionSuffix={suffix}", command)
            stamped = "5.0.0-" + suffix if suffix else "5.0.0"
            self.assertIn(f"-p:Version={stamped}", command)
            self.assertEqual("-p:UseSPT5Packages=true" in command, target == "5.0")

    def test_installable_archives_and_burst(self):
        il2cpp = self.archive("5.0")
        self.put(release.CLIENT + "SAIN.Burst.dll")
        self.put(release.CLIENT + "SAIN.Burst_win_x86_64.dll")
        mono = self.archive("4.1")
        for path, target, count in ((mono, "4.1", 13), (il2cpp, "5.0", 11)):
            self.assertEqual(path.name, f"SAIN.5.0.0-rc4-SPT-{target}.zip")
            with zipfile.ZipFile(path) as archive:
                files = archive.namelist()
                self.assertEqual(len(files), count)
                self.assertEqual({name.split("/")[0] for name in files}, {"BepInEx", "SPT_Runtime"})
                self.assertEqual(any("Burst" in name for name in files), target == "4.1")

    def test_reject_incomplete_or_contaminated_output(self):
        with self.assertRaises(ValueError):
            self.archive("4.1")  # Missing both Burst libraries.
        self.put(release.CLIENT + "Assembly-CSharp.dll")
        with self.assertRaises(ValueError):
            self.archive("5.0")

    def test_reject_mixed_preset_versions(self):
        (self.stage / release.SERVER / "SAIN.Preset.Shared.dll").write_bytes(b"old")
        with self.assertRaises(ValueError):
            self.archive("5.0")
