# Annotate

Annotate is an MCP server and GUI for immutable Markdown plan revisions, one review per revision, and feedback back to the agent.

The agent submits a plan as Markdown. You open one revision, leave annotations where the text should change, and finish the review. When you request changes, feedback goes back to the agent; older revisions stay on the plan.

![Review page with a deletion, a comment, and an answered decision fence](docs/images/review-ui.webp)

## Run it

Annotate ships as a Docker image for linux/amd64 and linux/arm64. Each `v*` release publishes it. If `docker pull` fails with `denied` or `not found`, no release has been tagged yet; [build from source](docs/development/README.md#build-from-source) instead.

```bash
docker pull ghcr.io/yannikg/annotate-mcp:latest
docker run -d --name annotate --restart unless-stopped --read-only --tmpfs /tmp \
  -p 127.0.0.1:24173:24173 -v annotate-data:/data \
  ghcr.io/yannikg/annotate-mcp:latest
```

Or with Compose:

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

The site is at http://127.0.0.1:24173 and MCP at http://127.0.0.1:24173/mcp. The data lives on the `annotate-data` volume. `latest` follows each release; use a tag such as `vX.Y.Z` to stay on one version.

Connect Claude Code for all your projects:

```bash
claude mcp add --scope user --transport http annotate http://127.0.0.1:24173/mcp
```

Cursor, in `~/.cursor/mcp.json`:

```json
{
  "mcpServers": {
    "annotate": {
      "url": "http://127.0.0.1:24173/mcp"
    }
  }
}
```

Codex, OpenCode, and the rules for each agent are in the [installation guide](docs/installation/README.md#connect-an-agent), along with story hosts and updates. Then add the [agent skills](docs/wiki/agent-skills.md) for writing plans and documents.

How to use Annotate lives on the [wiki](https://github.com/YannikG/annotate-mcp/wiki).
