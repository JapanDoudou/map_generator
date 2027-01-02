import struct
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

    def test_MG_120_landmarks(self):
        with tempfile.TemporaryDirectory() as folder:
            source, prefix = Path(folder) / "in", Path(folder) / "map"
            sites = json.loads(Path("profiles/exploration.json").read_text())
            profile = dict(version=1, seed=77, grid=dict(width=239, height=211),
                           citiesPerContinent=2, exploration=sites)
            source.write_text(json.dumps(profile))
            result = self.cli("terrain", source, prefix)
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertIn("ruins=1 monuments=1", result.stdout)
            pixels = prefix.with_suffix(".network.ppm").read_bytes()
            for color in ("66f4ff", "ffc989"):
                self.assertEqual(pixels.count(bytes.fromhex(color)), 1)
            sites["fixedRuins"] = [dict(x=0, y=0)]
            source.write_text(json.dumps(profile))
            result = self.cli("terrain", source, Path(folder) / "rejected")
            self.assertEqual(result.returncode, 1)
            self.assertIn("(0,0)", result.stderr)
            self.assertFalse(list(Path(folder).glob("rejected.*")))

    def test_MG_053_camps(self):
        with tempfile.TemporaryDirectory() as folder:
            source, prefix = Path(folder) / "in", Path(folder) / "map"
            camps = json.loads(Path("profiles/camps.json").read_text())
            profile = dict(version=1, seed=77, grid=dict(width=239, height=211),
                           citiesPerContinent=2, camps=camps)
            source.write_text(json.dumps(profile))
            result = self.cli("terrain", source, prefix)
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertIn("camps=2 isolated=1", result.stdout)
            pixels = prefix.with_suffix(".network.ppm").read_bytes()
            for color in ("b7ed43", "ff8d38"):
                self.assertEqual(pixels.count(bytes.fromhex(color)), 1)
            camps["isolated"] = -1
            source.write_text(json.dumps(profile))
            result = self.cli("profile", source, prefix)
            self.assertEqual(result.returncode, 1)
            self.assertIn("Camps", result.stderr)

    def test_MG_052_dungeons(self):
        with tempfile.TemporaryDirectory() as folder:
            source, prefix = Path(folder) / "in", Path(folder) / "map"
            profile = dict(version=1, seed=77, grid=dict(width=239, height=211),
                           citiesPerContinent=2, caves=dict(min=0, max=0), dungeons=dict(min=2, max=2))
            source.write_text(json.dumps(profile))
            result = self.cli("terrain", source, prefix)
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertIn("caves=0 dungeons=2 underground=0", result.stdout)
            pixels = prefix.with_suffix(".network.ppm").read_bytes()
            self.assertEqual(pixels.count(bytes.fromhex("ff66ef")), 2)
            profile["undergroundDungeons"] = 1
            source.write_text(json.dumps(profile))
            result = self.cli("terrain", source, Path(folder) / "bad")
            self.assertEqual(result.returncode, 1)
            self.assertIn("UndergroundDungeons", result.stderr)
            self.assertFalse(list(Path(folder).glob("bad*")))
            source.write_text('{"version":1,"dungeons":null}')
            result = self.cli("profile", source, prefix)
            self.assertEqual(result.returncode, 1)
            self.assertIn("dungeons", result.stderr.lower())

    def test_MG_129_lexicon(self):
        with tempfile.TemporaryDirectory() as folder:
            source, saved = Path(folder) / "in", Path(folder) / "out"
            profile = dict(version=1, nameLexicon=["Sélune", "Val d’Aube"])
            source.write_text(json.dumps(profile))
            result = self.cli("profile", source, saved)
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertEqual(json.loads(saved.read_text())["nameLexicon"], profile["nameLexicon"])
            for invalid in [[], [None], [" "], [" Cité"], ["a\nb"], ["x" * 41]]:
                profile["nameLexicon"] = invalid
                source.write_text(json.dumps(profile))
                result = self.cli("profile", source, saved)
                self.assertEqual(result.returncode, 1)
                self.assertIn("NameLexicon", result.stderr)

    def test_MG_117_progression(self):
        with tempfile.TemporaryDirectory() as folder:
            source, prefix = Path(folder) / "in", Path(folder) / "tile"
            rules = json.loads(Path("profiles/progression.json").read_text())
            data = dict(version=1, grid=dict(width=97, height=83), progression=rules)
            source.write_text(json.dumps(data))
            result = self.cli("profile", source, prefix)
            self.assertEqual(result.returncode, 0, result.stderr)
            effective = json.loads(prefix.read_text())["progression"]
            self.assertEqual(effective["rules"][0]["scope"], "Territory")
            result = self.cli("terrain", source, Path(folder) / "invalid")
            self.assertEqual(result.returncode, 1)
            self.assertIn("départ 54980 absent", result.stderr)
            self.assertFalse(list(Path(folder).glob("invalid*")))

    def test_MG_119_resources(self):
        with tempfile.TemporaryDirectory() as folder:
            source, prefix = Path(folder) / "in", Path(folder) / "tile"
            data = dict(version=1, seed=77, grid=dict(width=377, height=351),
                        citiesPerContinent=2, terrain=dict(minimumArea=60000),
                        berryBushes=4, ironVeins=2)
            source.write_text(json.dumps(data))
            result = self.cli("terrain", source, prefix)
            self.assertEqual(result.returncode, 0, result.stderr)
            pixels = prefix.with_suffix(".entities.ppm").read_bytes()
            for color, count in (("fa4859", 4), ("62e5ff", 2), ("239ebe", 12)):
                self.assertEqual(pixels.count(bytes.fromhex(color)), count)
            data["berryBushes"] = 999999
            source.write_text(json.dumps(data))
            result = self.cli("terrain", source, Path(folder) / "invalid")
            self.assertEqual(result.returncode, 1)
            self.assertIn("berryBushes quota 999999", result.stderr)
            self.assertFalse(list(Path(folder).glob("invalid*")))

    def test_MG_101_city(self):
        with tempfile.TemporaryDirectory() as folder:
            source, prefix = Path(folder) / "in", Path(folder) / "tile"
            data = dict(version=1, seed=77, grid=dict(width=377, height=351),
                        citiesPerContinent=2, terrain=dict(minimumArea=60000),
                        city=dict(version=1, side=32))
            source.write_text(json.dumps(data))
            result = self.cli("terrain", source, prefix)
            self.assertEqual(result.returncode, 0, result.stderr)
            pixels = prefix.with_suffix(".entities.ppm").read_bytes()
            self.assertGreater(pixels.count(bytes.fromhex("ff41a6")), 2)
            self.assertIn(bytes.fromhex("fff1c4"), pixels)
            for service in ("bb91ff", "9ce45a", "ff8844"):
                self.assertEqual(pixels.count(bytes.fromhex(service)), 2 * 19)

    def test_MG_045_settlements(self):
        with tempfile.TemporaryDirectory() as folder:
            source, prefix = Path(folder) / "in", Path(folder) / "tile"
            data = json.loads(Path("profiles/terrain-1024.json").read_text())
            data.update(grid={"width": 512, "height": 512}, citiesPerContinent=2,
                        connections={"preset": "Connected"})
            data["terrain"]["minimumArea"] = 18750
            source.write_text(json.dumps(data))
            result = self.cli("terrain", source, prefix)
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertIn("cities=6 villages=3", result.stdout)
            self.assertIn(bytes.fromhex("ff745c"), prefix.with_suffix(".network.ppm").read_bytes())
            entities = prefix.with_suffix(".entities.ppm").read_bytes()
            self.assertEqual(entities.count(bytes.fromhex("ffcc45")), 6 * 19)
            self.assertEqual(entities.count(bytes.fromhex("ff41a6")), 6)
            for count in [-1, 13]:
                data["citiesPerContinent"] = count
                source.write_text(json.dumps(data))
                bad = self.cli("profile", source, prefix)
                self.assertNotEqual(bad.returncode, 0)
                self.assertIn("CitiesPerContinent", bad.stderr)

    def test_MG_044_bridges(self):
        with tempfile.TemporaryDirectory() as folder:
            source, prefix = Path(folder) / "in", Path(folder) / "tile"
            data = json.loads(Path("profiles/terrain-1024.json").read_text())
            data.update(grid={"width": 512, "height": 512}, connections={"preset": "Partial"})
            data["terrain"]["minimumArea"] = 18750
            source.write_text(json.dumps(data))
            result = self.cli("terrain", source, prefix)
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertIn("bridges=1", result.stdout)
            self.assertIn(bytes.fromhex("ffb64b"), prefix.with_suffix(".network.ppm").read_bytes())

    def test_MG_043_connections(self):
        with tempfile.TemporaryDirectory() as folder:
            source, saved = Path(folder) / "in", Path(folder) / "out"
            pair = {"first": 2, "second": 1, "rule": "Required"}
            data = {"version": 1, "continents": {"min": 3, "max": 3},
                    "connections": {"preset": "Partial", "pairs": [pair]}}
            source.write_text(json.dumps(data))
            result = self.cli("profile", source, saved)
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertEqual(json.loads(saved.read_text())["connections"], data["connections"])
            pair["first"] = 3
            source.write_text(json.dumps(data))
            result = self.cli("profile", source, saved)
            self.assertNotEqual(result.returncode, 0)
            self.assertIn("1–3", result.stderr)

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

    def test_MG_010_preview(self):
        with tempfile.TemporaryDirectory() as folder:
            output = Path(folder) / "map.ppm"
            result = self.cli("sample", output)
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertTrue(output.exists(), result.stdout)
            header = b"P6\n512 512\n255\n"
            data = output.read_bytes()
            self.assertTrue(data.startswith(header))
            self.assertEqual(len(data), len(header) + 512 * 512 * 3)
            self.assertGreater(len(set(data[len(header):])), 50)

    def test_MG_034_terrain(self):
        with tempfile.TemporaryDirectory() as folder:
            base = Path(folder) / "terrain"
            result = self.cli("terrain", "profiles/terrain-1024.json", base)
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertIn("continents=3", result.stdout)
            self.assertIn("biomes=2", result.stdout)
            preview = base.with_suffix(".ppm").read_bytes()
            for name in ("temperature", "humidity", "forest", "biomes"):
                climate = base.with_suffix(f".{name}.ppm").read_bytes()
                self.assertEqual(len(climate), len(preview))
                self.assertNotEqual(climate, preview)
            heights = base.with_suffix(".pgm").read_bytes()
            self.assertTrue(preview.startswith(b"P6\n1024 1024\n255\n"))
            self.assertEqual(len(preview.split(b"\n", 3)[3]), 3 * 1024**2)
            self.assertTrue(heights.startswith(b"P5\n1024 1024\n65535\n"))
            data = heights.split(b"\n", 3)[3]
            self.assertEqual(len(data), 2 * 1024**2)
            self.assertLessEqual(int.from_bytes(data[:2], "big"), 32768)
            self.assertGreater(sum(z > 32768 for z, in struct.iter_unpack(">H", data)), 225000)
