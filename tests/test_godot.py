"""Run the configured startup scene in Godot .NET."""
import os
import shutil
import subprocess
import unittest
from pathlib import Path


class GodotTests(unittest.TestCase):
    def test_MG_004_main_scene_headless(self):
        godot = (
            os.environ.get("GODOT_BIN")
            or shutil.which("godot")
            or "/Applications/Godot_mono.app/Contents/MacOS/Godot"
        )
        self.assertTrue(shutil.which(godot), "Set GODOT_BIN to Godot .NET 4.8")
        project = Path("src/MapGenerator.Godot")
        subprocess.run(
            ["dotnet", "build", project / "MapGenerator.Godot.csproj", "--disable-build-servers"],
            check=True,
        )
        probe = Path("tests/main_scene.gd").resolve()
        result = subprocess.run(
            [godot, "--headless", "--path", project, "--script", probe],
            stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, timeout=30,
        )
        self.assertEqual(result.returncode, 0, result.stdout)
        self.assertNotIn("ERROR:", result.stdout)
        self.assertIn("MG-004: Main (Label) ready", result.stdout.splitlines())
