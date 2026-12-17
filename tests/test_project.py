"""Integration checks shared by local runs and GitHub Actions."""
import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path


class ProjectTests(unittest.TestCase):
    def test_MG_001_build_and_isolation(self):
        subprocess.run(["sh", "tests/MG-001.sh"], check=True)

    def test_commit_messages(self):
        subprocess.run(["sh", "tests/commit-msg.sh"], check=True)

    def test_MG_002_runner_reports_failure(self):
        # Keep the failing fixture outside the real suite and its report.
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            tests = root / "tests"
            tests.mkdir()
            shutil.copy("tests/run.sh", tests)
            (tests / "test_fixture.py").write_text(
                "import unittest\n"
                "class Fixture(unittest.TestCase):\n"
                "    def test_injected_failure(self):\n"
                "        self.fail('MG-002 sentinel')\n",
                encoding="utf-8",
            )
            result = subprocess.run(
                ["sh", "tests/run.sh"], cwd=root, capture_output=True, text=True
            )
            self.assertEqual(result.returncode, 1, result.stderr)
            report = (root / "TestResults/tests.log").read_text(encoding="utf-8")
            self.assertIn("FAIL: test_injected_failure", report)
            self.assertIn("AssertionError: MG-002 sentinel", report)
            self.assertEqual(report, result.stdout)
