"""Run the configured startup scene in Godot .NET."""
import os
import shutil
import subprocess
import unittest
from pathlib import Path


class GodotTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        godot = (
            os.environ.get("GODOT_BIN")
            or shutil.which("godot")
            or "/Applications/Godot_mono.app/Contents/MacOS/Godot"
        )
        cls.godot = godot
        project = Path("src/MapGenerator.Godot")
        subprocess.run(
            ["dotnet", "build", project / "MapGenerator.Godot.csproj", "--disable-build-servers"],
            check=True,
        )

    def probe(self, filename, marker):
        probe = Path("tests", filename).resolve()
        result = subprocess.run(
            [self.godot, "--headless", "--path", "src/MapGenerator.Godot", "--script", probe],
            stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, timeout=30,
        )
        self.assertEqual(result.returncode, 0, result.stdout)
        self.assertNotIn("ERROR:", result.stdout)
        self.assertIn(marker, result.stdout.splitlines())

    def test_MG_004_main_scene_headless(self):
        self.probe("main_scene.gd", "MG-004: Main (Label) ready")

    def test_MG_013_inspect(self):
        self.probe("atlas.gd", "MG-013 OK")

    def test_MG_014_cancel(self):
        self.probe("cancel.gd", "MG-014 OK")

    def test_MG_019_placement(self):
        self.probe("placement.gd", "MG-019 OK")

    def test_MG_024_route(self):
        self.probe("route.gd", "MG-024 OK")
