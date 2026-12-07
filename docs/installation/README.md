# Installation guide

Annotate runs from the published Docker image `ghcr.io/yannikg/annotate-mcp`. You need Docker. The .NET SDK and a clone are not required.

The release workflow publishes the image for linux/amd64 and linux/arm64 on every `v*` tag, as `vX.Y.Z` and `latest`. If `docker pull` fails with `not found`, check that the tag exists on the [releases page](https://github.com/YannikG/annotate-mcp/releases), or [build from source](../development/README.md#build-from-source). The agent pages apply either way once something is listening on `127.0.0.1:24173`.

## Run

```bash
docker pull ghcr.io/yannikg/annotate-mcp:latest
docker run -d --name annotate --restart unless-stopped --read-only --tmpfs /tmp \
  -p 127.0.0.1:24173:24173 -v annotate-data:/data \
  ghcr.io/yannikg/annotate-mcp:latest
```

The site is at http://127.0.0.1:24173. MCP is at http://127.0.0.1:24173/mcp. The port is bound to `127.0.0.1`, so only this machine reaches it.

`docker logs annotate` shows the output. `docker stop annotate` stops it, and `docker start annotate` starts it again.

## Compose

The same setup as a `compose.yaml`:

```yaml
services:
  annotate:
    image: ghcr.io/yannikg/annotate-mcp:latest
    restart: unless-stopped
    read_only: true
    ports:
      - "127.0.0.1:24173:24173"
    volumes:
      - annotate-data:/data
    tmpfs:
      - /tmp

volumes:
  annotate-data:
```

```bash
docker compose up -d
```

The `compose.yaml` in this repository builds the checkout instead. That one is for [building from source](../development/README.md#build-from-source).

## Versions

`latest` moves to each new release. For a setup that only changes when you change it, use a release tag such as `ghcr.io/yannikg/annotate-mcp:vX.Y.Z` in `docker run` or in `image:`. Each image tag matches a [Git tag](https://github.com/YannikG/annotate-mcp/tags).

To update with `docker run`, pull the new tag, remove the container, and run the command above again. The data stays on the volume.

```bash
docker pull ghcr.io/yannikg/annotate-mcp:latest
docker rm -f annotate
```

With Compose, run `docker compose pull` and then `docker compose up -d`.

## Data

`annotate.db` lives in `/data` inside the container, on the `annotate-data` volume. Removing the container keeps the volume. `docker volume rm annotate-data` deletes the data.

The image sets `Annotate__DataDir=/data`, `Annotate__OpenBrowser=false`, and `ASPNETCORE_URLS=http://0.0.0.0:24173`. You do not need to pass them.

## Story hosts

With no story-host setting, every story URL is refused. A host matches that hostname only, so `docs.example.com` and `example.com` are separate entries. `*` matches no host.

With `docker run`, add one `-e` per host before the image name:

```bash
  -e Annotate__TrustedStoryDomains__0=jira.example.net \
  -e Annotate__TrustedStoryDomains__1=github.com \
```

With Compose, add them under the service:

```yaml
    environment:
      Annotate__TrustedStoryDomains__0: jira.example.net
      Annotate__TrustedStoryDomains__1: github.com
```

## Connect an agent

Claude Code, for every project of this user:

```bash
claude mcp add --scope user --transport http annotate http://127.0.0.1:24173/mcp
```

Without `--scope user` the server is added for the current project only.

Cursor reads `~/.cursor/mcp.json` for every project and `.cursor/mcp.json` for one project:

```json
{
  "mcpServers": {
    "annotate": {
      "url": "http://127.0.0.1:24173/mcp"
    }
  }
}
```

## Agents

Each page connects the server and gives the rule that makes that agent call `annotate_plan`.

| Agent | Page |
| --- | --- |
| Claude Code | [claude-code/README.md](claude-code/README.md) |
| Codex | [codex/README.md](codex/README.md) |
| Cursor | [cursor/README.md](cursor/README.md) |
| OpenCode | [opencode/README.md](opencode/README.md) |

After the server is connected, install the [agent skills](../wiki/agent-skills.md). They teach the agent how to write and revise plans and documents for Annotate.

Then ask the agent for a plan and [review it](../wiki/review-a-plan.md). If something fails, see [troubleshooting](../wiki/troubleshooting.md).
