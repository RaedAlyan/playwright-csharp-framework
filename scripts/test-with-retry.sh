#!/usr/bin/env bash
# Runs one test project. If tests fail, runs the failing fixtures once more.
# Used in CI only: locally, run `dotnet test` with no retries so flaky tests show up at once.
#
# Usage: scripts/test-with-retry.sh <test project> <results directory>
set -uo pipefail

project=$1
results=$2

dotnet test "$project" --logger "trx;LogFileName=attempt-1.trx" --results-directory "$results" && exit 0

# The fixtures (test classes) that had a failed test in the first attempt.
filter=$(python3 - "$results/attempt-1.trx" <<'PY'
import sys
import xml.etree.ElementTree as ET

ns = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
root = ET.parse(sys.argv[1]).getroot()
failed_ids = {r.get("testId") for r in root.iterfind(".//t:UnitTestResult", ns) if r.get("outcome") == "Failed"}
classes = sorted({
    test.find("t:TestMethod", ns).get("className")
    for test in root.iterfind(".//t:UnitTest", ns)
    if test.get("id") in failed_ids
})
print("|".join(f"FullyQualifiedName~{c}." for c in classes))
PY
)

if [ -z "$filter" ]; then
  echo "The first attempt failed before any test failed (for example the build), so there is nothing to retry."
  exit 1
fi

echo "Retrying the failing fixtures once: $filter"
TEST_RUN_IS_RETRY=1 dotnet test "$project" --no-build --filter "$filter" --logger "trx;LogFileName=attempt-2.trx" --results-directory "$results"
