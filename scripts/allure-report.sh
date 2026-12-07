#!/usr/bin/env bash
# Builds one Allure report from the latest results of both test projects (API and UI) into allure-report/.
# Needs the Allure CLI (brew install allure).
#
# Usage: scripts/allure-report.sh          build the report
#        scripts/allure-report.sh open     build it and open it in the browser
set -euo pipefail
cd "$(dirname "$0")/.."

results=()
for dir in tests/*/bin/Debug/net10.0/allure-results; do
  [ -d "$dir" ] && results+=("$dir")
done

if [ ${#results[@]} -eq 0 ]; then
  echo "No Allure results found: run dotnet test first."
  exit 1
fi

# A test that passed only on the CI retry (scripts/test-with-retry.sh) has an earlier failed result with the
# same historyId in the same results directory. Allure shows that result under Retries but does not mark the
# test flaky, so mark its latest result flaky here. Local runs have no retries, so this changes nothing there.
python3 - "${results[@]}" <<'PY'
import glob
import json
import os
import sys
from collections import defaultdict

for directory in sys.argv[1:]:
    attempts = defaultdict(list)
    for path in glob.glob(os.path.join(directory, "*-result.json")):
        with open(path) as file:
            result = json.load(file)
        attempts[result["historyId"]].append((result.get("start", 0), path, result))

    for runs in attempts.values():
        runs.sort(key=lambda run: run[0])
        _, latest_path, latest = runs[-1]
        failed_before = any(result["status"] in ("failed", "broken") for _, _, result in runs[:-1])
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
