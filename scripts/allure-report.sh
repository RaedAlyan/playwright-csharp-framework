#!/usr/bin/env bash
# Builds one Allure report into allure-report/, by default from the latest local results of both test projects (API and UI).
# Needs the Allure CLI (brew install allure).
#
# Usage: scripts/allure-report.sh                  build the report from the local results
#        scripts/allure-report.sh open             build it and open it in the browser
#        scripts/allure-report.sh DIR [DIR...]     build it from these results directories (CI: one per browser and project)
set -euo pipefail
cd "$(dirname "$0")/.."

results=()
if [ $# -gt 0 ] && [ "$1" != "open" ]; then
  results=("$@")
else
  for dir in tests/*/bin/Debug/net10.0/allure-results; do
    [ -d "$dir" ] && results+=("$dir")
  done
fi

if [ ${#results[@]} -eq 0 ]; then
  echo "No Allure results found: run dotnet test first."
  exit 1
fi

# A test that passed only on the CI retry (scripts/test-with-retry.sh) has an earlier failed result with the
# same historyId in the same results directory. Allure shows that result under Retries but does not mark the
# test flaky, so mark its latest result flaky here, in the result file itself (marking twice changes nothing).
# Local runs have no retries, so this changes nothing there.
python3 - "${results[@]}" <<'PY'
import glob
import json
import os
import sys
from collections import defaultdict

for directory in sys.argv[1:]:
    attempts_by_history_id = defaultdict(list)
    for path in glob.glob(os.path.join(directory, "*-result.json")):
        with open(path) as file:
            result = json.load(file)
        if "historyId" in result:
            attempts_by_history_id[result["historyId"]].append((result.get("start", 0), path, result))

    for attempts in attempts_by_history_id.values():
        attempts.sort(key=lambda attempt: attempt[0])
        _, latest_path, latest = attempts[-1]
        failed_before = any(result["status"] in ("failed", "broken") for _, _, result in attempts[:-1])
        if latest["status"] == "passed" and failed_before:
            latest["statusDetails"] = {**(latest.get("statusDetails") or {}), "flaky": True}
            with open(latest_path, "w") as file:
                json.dump(latest, file)
            print(f"Flaky (passed only on the retry): {latest['fullName']}")
PY

allure generate "${results[@]}" --clean --output allure-report

if [ "${1:-}" = "open" ]; then
  allure open allure-report
fi
