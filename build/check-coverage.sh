#!/usr/bin/env bash
# Fails when the line coverage of the business-rule assemblies drops below the minimum.
# Usage: build/check-coverage.sh TestResults/coverage/Summary.json
set -euo pipefail

summary="$1"
minimum="${MIN_LINE_COVERAGE:-95}"
status=0

for assembly in NearMiss.Domain NearMiss.Application; do
    coverage=$(jq -r --arg name "$assembly" '.coverage.assemblies[] | select(.name == $name) | .coverage' "$summary")
    if [ -z "$coverage" ]; then
        echo "::error::$assembly is missing from the coverage report"
        status=1
    elif awk -v c="$coverage" -v m="$minimum" 'BEGIN { exit !(c < m) }'; then
        echo "::error::$assembly line coverage is $coverage%, below the $minimum% minimum"
        status=1
    else
        echo "$assembly line coverage: $coverage% (minimum $minimum%)"
    fi
done

exit "$status"
