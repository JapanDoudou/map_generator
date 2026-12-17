#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
mkdir -p TestResults
report=TestResults/tests.log
status=0
python3 -m unittest discover -s tests -p 'test_*.py' -v >"$report" 2>&1 || status=$?
cat "$report"
exit "$status"
