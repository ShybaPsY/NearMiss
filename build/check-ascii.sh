#!/usr/bin/env bash
# Fails when a project file contains a character outside ASCII: emoji, smart quotes, dashes,
# byte order marks. Third-party libraries (wwwroot/lib) and images are not checked.
set -euo pipefail

found=$(git ls-files -z -- . \
        ':(exclude)src/NearMiss.Web/wwwroot/lib/**' ':(exclude)*.png' ':(exclude)*.ico' ':(exclude)*.svg' \
    | xargs -0 grep -nIP '[^\x00-\x7F]' || true)

if [ -n "$found" ]; then
    echo "::error::Non-ASCII characters found:"
    echo "$found"
    exit 1
fi
echo "All project files are plain ASCII."
