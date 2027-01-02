"""Run the configured startup scene in Godot .NET."""
import json
import tempfile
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
        project = Path("godot/MapGenerator.Editor")
        subprocess.run(
            ["dotnet", "build", project / "MapGenerator.Godot.csproj", "--disable-build-servers"],
            check=True,
        )

    def probe(self, filename, marker, timeout=30, args=()):
        probe = Path("tests", filename).resolve()
        result = subprocess.run(
            [self.godot, "--headless", "--path", "godot/MapGenerator.Editor", "--script", probe, *args],
            stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, timeout=timeout,
        )
        self.assertEqual(result.returncode, 0, result.stdout)
        self.assertNotIn("ERROR:", result.stdout)
        self.assertIn(marker, result.stdout.splitlines())
        return result.stdout

    def test_MG_120_landmarks(self):
        path = Path("profiles/exploration.json").resolve()
        self.probe("landmarks.gd", "MG-120 OK", args=("--", f"--exploration={path}"))

    def test_MG_120_saves(self):
        with tempfile.TemporaryDirectory() as folder:
            profile = Path(folder) / "temporary-mg120-probe.json"
            profile.write_text(Path("profiles/exploration.json").read_text())
            self.probe("tree_save.gd", "MG-120 saves", timeout=60,
                       args=("--", f"--exploration={profile}", "--check-profile"))

    def test_MG_053_saves(self):
        with tempfile.TemporaryDirectory() as folder:
            profile = Path(folder) / "temporary-mg053-probe.json"
            profile.write_text(Path("profiles/camps.json").read_text())
            self.probe("tree_save.gd", "MG-053 saves", timeout=60,
                       args=("--", f"--camps={profile}", "--check-profile"))

    def test_MG_053_camps(self):
        path = Path("profiles/camps.json").resolve()
        self.probe("camps.gd", "MG-053 OK", args=("--", f"--camps={path}"))

    def test_MG_052_dungeons(self):
        self.probe("dungeons.gd", "MG-052 OK")

    def test_MG_129_names(self):
        self.probe("names.gd", "MG-129 OK")

    def test_MG_124_tree_profiles(self):
        with tempfile.TemporaryDirectory() as folder:
            profile = Path(folder) / "temporary-mg124-probe.json"
            profile.write_text(Path("profiles/progression.json").read_text())
            self.probe("tree_save.gd", "MG-124 saves", timeout=60,
                       args=("--", f"--progression={profile}", "--check-profile"))

    def test_MG_124_frontiers(self):
        path = Path("profiles/progression.json").resolve()
        self.probe("frontiers.gd", "MG-124 OK", args=("--", f"--progression={path}"))

        with tempfile.TemporaryDirectory() as folder:
            data = json.loads(path.read_text())
            data["rules"][0].update(scope="Passage", barrier="Geographic",
                                    passage=dict(fromX=871, fromY=162, toX=871, toY=163))
            local = Path(folder) / "local.json"
            local.write_text(json.dumps(data))
            self.probe("frontiers.gd", "MG-124 OK", args=("--", f"--progression={local}", "--local"))

    def test_MG_117_progression(self):
        path = Path("profiles/progression.json").resolve()
        self.probe("progression.gd", "MG-117 OK", args=("--", f"--progression={path}"))
        with tempfile.TemporaryDirectory() as folder:
            data = json.loads(path.read_text())
            data["rules"].append(dict(id="porte", source=54980, target=167784,
                                      scope="Passage", barrier="Geographic", mode="All",
                                      passage=dict(fromX=871, fromY=162, toX=871, toY=163),
                                      objectives=[dict(kind="CityEvent", id="phare", cityId="city-1"),
                                                  dict(kind="Dungeon", id="cave")]))
            combined = Path(folder) / "combined.json"
            combined.write_text(json.dumps(data))
            self.probe("progression.gd", "MG-117 OK", args=("--", f"--progression={combined}", "--combined"))
        for bad in (path.parent / "missing.json", Path("README.md").resolve()):
            self.probe("progression.gd", "MG-117 invalid", args=("--", f"--progression={bad}", "--invalid"))

    def test_MG_116_territories(self):
        self.probe("territories.gd", "MG-116 OK")

    def test_MG_115_wetlands(self):
        self.probe("wetlands.gd", "MG-115 OK")

    def test_MG_114_coast(self):
        self.probe("coast.gd", "MG-114 OK")

    def test_MG_119_resources(self):
        self.probe("resources.gd", "MG-119 OK")

    def test_MG_118_rocks(self):
        self.probe("rocks.gd", "MG-118 OK")

    def test_MG_131_zoom(self):
        self.probe("zoom.gd", "MG-131 OK")

    def test_MG_061_tree_save(self):
        self.probe("tree_save.gd", "MG-061 OK", timeout=60)

    def test_MG_059_grass(self):
        self.probe("grass.gd", "MG-059 OK")

    def test_MG_058_forest(self):
        self.probe("forest.gd", "MG-058 OK")

    def test_MG_057_poisson(self):
        self.probe("poisson.gd", "MG-057 OK")

    def test_MG_100_city(self):
        self.probe("city.gd", "MG-100 OK", timeout=60)

    def test_MG_046_entities(self):
        self.probe("entities.gd", "MG-046 OK")

    def test_MG_099_live(self):
        self.probe("live.gd", "MG-099 OK")

    def test_MG_045_startup(self):
        self.probe("network_startup.gd", "MG-045 startup OK")

    def test_MG_045_settlements(self):
        self.probe("settlements.gd", "MG-045 OK")

    def test_MG_044_bridges(self):
        self.probe("bridges.gd", "MG-044 OK")

    def test_MG_043_connections(self):
        self.probe("connections.gd", "MG-043 OK")

    def test_MG_097_biomes(self):
        # Startup and three full 1024² runs, including all eight live phases.
        self.probe("biomes.gd", "MG-097 OK", timeout=60)

    def test_MG_087_generation(self):
        self.probe("generation.gd", "MG-087 OK")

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

    def test_MG_030_network(self):
        import json
        output = self.probe("network.gd", "MG-030 OK")
        graph = next(row[6:] for row in output.splitlines() if row.startswith("GRAPH "))
        cli = subprocess.check_output(
            ["dotnet", "run", "--project", "src/MapGenerator.Cli", "--", "network"], text=True)
        self.assertEqual(json.loads(graph), json.loads(cli))
        self.assertEqual(len(json.loads(graph)["Candidates"]), 3)
