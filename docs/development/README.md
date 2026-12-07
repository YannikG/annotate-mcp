# Development guide

People who only use Annotate run the published image from the [installation guide](../installation/README.md). This page builds it from a clone.

## Build from source

You need the .NET 10 SDK, Node.js, and the dev dependencies from `npm ci` (ast-grep 0.45.3 and jsdom for the JavaScript tests).

```bash
npm install -g @ast-grep/cli@0.45.3
```

```bash
dotnet run --project src/Annotate.Web
```

The site listens on http://127.0.0.1:24173. MCP is at http://127.0.0.1:24173/mcp.

### Docker

`compose.yaml` builds the image from the Dockerfile in this checkout and publishes the site on http://127.0.0.1:24173. Only Docker is needed for this; the .NET SDK runs inside the build. The process inside the container listens on `0.0.0.0:24173`. SQLite lives on the `annotate-data` volume, mounted at `/data`.

```bash
docker compose up --build
docker compose down
```

The container ships with no trusted story hosts. Add them in a gitignored `compose.override.yaml` beside `compose.yaml`. `docker compose up` merges it:

```yaml
services:
  annotate:
    environment:
      Annotate__TrustedStoryDomains__0: jira.example.net
```

`Annotate__TrustedStoryDomains__1` is the next host.

## Settings

The database file is `annotate.db`. Annotate uses `Annotate:DataDir` when that setting is set, otherwise `$XDG_CONFIG_HOME/annotate`, otherwise `~/.config/annotate`.

- `Annotate:DataDir`
- `Annotate:TrustedStoryDomains`
- `Annotate:OpenBrowser`

`Annotate:TrustedStoryDomains` is a list of exact story-link hosts. With no entries, every story URL is refused. A host matches that hostname only, so `docs.example.com` and `example.com` are separate entries. `*` matches no host.

Set `Annotate__TrustedStoryDomains__0` to the host. The next host is `Annotate__TrustedStoryDomains__1`.

## Checks

Read [docs/design.md](../design.md) and [docs/vocabulary.md](../vocabulary.md) before changing the code. Read [docs/ui.md](../ui.md) before changing `Components/` or `wwwroot/css/`.

`build/check.sh` runs `dotnet format --verify-no-changes`, `ast-grep scan`, `ast-grep test`, `build/source-limits.sh`, `node --test "tests/js/*.test.mjs"`, `build/publish-wiki-test.sh`, `build/doc-links.sh`, `dotnet build`, and `dotnet test` without `Annotate.E2E.Tests`. The line script fails when a `.cs` or `.razor` file under `src/` or `tests/`, or a `.css` file under `src/Annotate.Web`, is over 500 physical lines. It skips `bin`, `obj`, `Migrations`, and `*.g.cs`. The link script fails when a relative link in `README.md`, `AGENTS.md`, `docs/`, or `skills/` names a missing file or heading, or when a page under `docs/` cannot be reached from `docs/README.md`.

Once, point Git at the hooks in this repo:

```bash
git config core.hooksPath .githooks
```

The hook runs `build/check.sh`.

Issues and pull requests are in the [contribution guide](../contributing/README.md).

## Browser tests

`tests/Annotate.E2E.Tests` drives the real app in headless Chromium with Playwright. Each run starts Annotate on Kestrel at a free loopback port with its own temporary `Annotate:DataDir`, seeds plans and documents through `/mcp` the way an agent does, and deletes that directory afterwards. The tests find elements by their `data-*` hooks and wait through Playwright, never with sleeps.

```bash
./build/e2e.sh
```

The script builds the project, installs Chromium into the Playwright cache (`~/Library/Caches/ms-playwright` on macOS, `~/.cache/ms-playwright` on Linux), and runs the tests. It installs through `bin/Debug/net10.0/playwright.ps1` when `pwsh` is on the path. Without `pwsh` it calls the Node driver that the Playwright package copies next to the tests; `playwright.ps1` hands its arguments to that same driver. On Linux CI it adds `--with-deps` for Chromium's system libraries. Once Chromium is installed, `dotnet test tests/Annotate.E2E.Tests` runs the tests alone. CI runs the script in the `e2e` job of `.github/workflows/quality.yml`.

## Screenshots

The images under `docs/images/` come from seeded demo data, not from a real project.

```bash
./build/screenshots.sh
```

The script builds the browser tests, installs Chromium, and runs the test class in the `Screenshots` category with `ANNOTATE_SCREENSHOTS` set to `docs/images`. The class seeds a project at `/home/dev/acme-shop` through `/mcp`, clicks through reviews like a person, and writes each page at 1440×900 as WebP. `build/e2e.sh` and CI leave that category out, and without `ANNOTATE_SCREENSHOTS` the class writes nothing. Change the demo content in `tests/Annotate.E2E.Tests/ScreenshotDemo.cs`, run the script, and look at every image before you commit it.
