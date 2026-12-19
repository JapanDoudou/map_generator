"""MG-086 — règles de lisibilité vérifiées sur du vrai C# analysé par Roslyn."""
import subprocess
import tempfile
import unittest
from pathlib import Path


class ReadabilityTests(unittest.TestCase):
    def test_MG_086_readability(self):
        with tempfile.TemporaryDirectory() as folder:
            source = Path(folder) / "Example.cs"

            def check(body):
                source.write_text("class Example { int Pick(bool a, bool b) {\n" + body + "\n} }")
                return subprocess.run(
                    ["sh", "scripts/readability.sh", str(source)],
                    text=True, capture_output=True
                )

            result = check("""if (a) return b ? 1 :
                (a ? 2 : 3);
                else if (a && b && a && b && a) { throw new System.Exception(); }
                else return (a ? b ? 1 : 2 : 3);""")
            self.assertEqual(result.returncode, 1, result.stderr)
            for code in ("MGCS001", "MGCS002", "MGCS003"):
                self.assertEqual(result.stderr.count(code), 2 if code != "MGCS002" else 1, result.stderr)
            self.assertIn("Example.cs(3,", result.stderr)
            valid = check("""// a ? b ? 1 : 2 : 3
                string s = "a ? b ? 1 : 2 : 3";
                if (a && b && a && b) return 1;
                return b ? 2 : 3;""")
            self.assertEqual(valid.returncode, 0, valid.stderr)

            loop = check("""while (a) {
                    if (b) continue; else break;
                    if (a) { break; } else return 0;
                }
                return 1;""")
            self.assertEqual(loop.returncode, 1, loop.stderr)
            self.assertEqual(loop.stderr.count("MGCS003"), 2, loop.stderr)
