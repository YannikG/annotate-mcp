#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

project=tests/Annotate.E2E.Tests
output="$project/bin/Debug/net10.0"

dotnet build "$project"

# Chromium only. On a Linux CI runner, --with-deps also installs the libraries Chromium needs.
install=(install chromium)
if [[ "${CI:-}" == "true" && "$(uname -s)" == "Linux" ]]; then
  install=(install --with-deps chromium)
fi

if command -v pwsh >/dev/null 2>&1; then
  pwsh "$output/playwright.ps1" "${install[@]}"
else
  # playwright.ps1 only forwards to this driver, which the package copies next to the tests.
  "$output"/.playwright/node/*/node "$output/.playwright/package/cli.js" "${install[@]}"
fi

# The Screenshots category writes docs/images; build/screenshots.sh runs it.
dotnet test "$project" --no-build --filter "Category!=Screenshots"
