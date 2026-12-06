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

allure generate "${results[@]}" --clean --output allure-report

if [ "${1:-}" = "open" ]; then
  allure open allure-report
fi
