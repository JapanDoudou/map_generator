import json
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
            data = json.loads(Path("profiles/terrain-1024.json").read_text())
            data.update(grid={"width": 512, "height": 512}, connections={"preset": "Partial"})
            data["terrain"]["minimumArea"] = 18750
            source = Path(folder) / "coastal.json"
            source.write_text(json.dumps(data))
            subprocess.run(["dotnet", "run", "--disable-build-servers", "--project",
                            "src/MapGenerator.Cli", "--", "terrain", source, prefix], check=True)
            self.assertEqual(pixels.with_suffix(".network").read_bytes(),
                             prefix.with_suffix(".network.ppm").read_bytes().split(b"\n", 3)[3])
            data["citiesPerContinent"] = 2
            source.write_text(json.dumps(data))
            subprocess.run(["dotnet", "run", "--disable-build-servers", "--project",
                            "src/MapGenerator.Cli", "--", "terrain", source, prefix], check=True)
            self.assertEqual(pixels.with_suffix(".populated").read_bytes(),
                             prefix.with_suffix(".network.ppm").read_bytes().split(b"\n", 3)[3])
            self.assertEqual(pixels.with_suffix(".entities").read_bytes(),
                             prefix.with_suffix(".entities.ppm").read_bytes().split(b"\n", 3)[3])
