import subprocess
import tempfile
import unittest
from pathlib import Path


class EditorTests(unittest.TestCase):
    def test_MG_087_generator_contract(self):
        with tempfile.TemporaryDirectory() as folder:
            pixels = Path(folder) / "pixels"
            prefix = Path(folder) / "terrain"
            subprocess.run(["dotnet", "run", "--disable-build-servers", "--project",
                            "tests/EditorChecks", "--", pixels], check=True)
            subprocess.run(["dotnet", "run", "--disable-build-servers", "--project",
                            "src/MapGenerator.Cli", "--", "terrain",
                            "profiles/terrain-1024.json", prefix], check=True)
            self.assertEqual(pixels.read_bytes(), prefix.with_suffix(".ppm").read_bytes().split(b"\n", 3)[3])
