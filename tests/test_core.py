import subprocess
import unittest


class CoreTests(unittest.TestCase):
    def test_core_contracts(self):
        subprocess.run(["dotnet", "run", "--project", "tests/CoreChecks"], check=True)
