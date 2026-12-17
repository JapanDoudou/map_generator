import json
from pathlib import Path
import subprocess
import tempfile
import unittest


class CliTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        subprocess.run(["dotnet", "build", "src/MapGenerator.Cli"], check=True)

    def cli(self, *args):
        return subprocess.run(
            ["dotnet", "src/MapGenerator.Cli/bin/Debug/net10.0/MapGenerator.Cli.dll", *args],
            text=True, capture_output=True,
        )

    def test_MG_008_effective_profile(self):
        with tempfile.TemporaryDirectory() as folder:
            source, saved, copy = (Path(folder) / name for name in ("in", "out", "copy"))
            settings = {"version": 1, "grid": {"width": 7, "height": 3}, "seed": 42,
                        "villageOverrides": {"1": {"min": 0, "max": 2}}}
            source.write_text(json.dumps(settings))
            for a, b in [(source, saved), (saved, copy)]:
                result = self.cli("profile", a, b)
                self.assertEqual(result.returncode, 0, result.stderr)
                self.assertTrue(b.exists(), result.stdout)
            self.assertEqual(saved.read_bytes(), copy.read_bytes())
            profile = json.loads(saved.read_text())
            self.assertEqual(profile["grid"], dict(settings["grid"], unitsPerTile=1, metersPerTile=1))
            self.assertEqual(profile["seed"], 42)
            self.assertEqual(profile["biomes"], {"min": 2, "max": 2})
            self.assertEqual(profile["villageOverrides"], settings["villageOverrides"])

    def test_MG_008_invalid_profile(self):
        with tempfile.TemporaryDirectory() as folder:
            source = Path(folder) / "in"
            saved = Path(folder) / "out"
            for data, error in [('{"version":99}', 'version 99'), ('{}', 'version'),
                                ('{"version":1,"grid":null}', 'grid'), ('{', 'json')]:
                source.write_text(data)
                result = self.cli("profile", source, saved)
                self.assertNotEqual(result.returncode, 0)
                self.assertIn(error, result.stderr.lower())
                self.assertFalse(saved.exists())
            self.assertNotEqual(self.cli("profile").returncode, 0)
