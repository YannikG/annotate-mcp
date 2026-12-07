#!/usr/bin/env bash
# Regenerates the documentation screenshots in docs/images from seeded demo data.
set -euo pipefail
cd "$(dirname "$0")/.."

project=tests/Annotate.E2E.Tests
output="$project/bin/Debug/net10.0"

dotnet build "$project"
if command -v pwsh >/dev/null 2>&1; then
  pwsh "$output/playwright.ps1" install chromium
else
  "$output"/.playwright/node/*/node "$output/.playwright/package/cli.js" install chromium
fi

ANNOTATE_SCREENSHOTS="$PWD/docs/images" dotnet test "$project" --no-build --filter "Category=Screenshots"
ls -l docs/images
