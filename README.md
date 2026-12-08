# Annotate

Annotate is an MCP server with a web page for reviewing what a coding agent writes: plans you approve before the agent builds them, and documents such as audits that stay open across many rounds. You mark what should change, the review goes back to the agent, and every revision stays.

![A plan review with the annotation popup open and a saved comment in the Annotations panel](docs/images/review.webp)

## Install

Annotate ships as a Docker image for linux/amd64 and linux/arm64.

```bash
docker pull ghcr.io/yannikg/annotate-mcp:latest
docker run -d --name annotate --restart unless-stopped --read-only --tmpfs /tmp \
  -p 127.0.0.1:24173:24173 -v annotate-data:/data \
  ghcr.io/yannikg/annotate-mcp:latest
```

The site is at http://127.0.0.1:24173 and MCP at http://127.0.0.1:24173/mcp. The data lives on the `annotate-data` volume. If `docker pull` fails with `not found`, check the tag against the [releases](https://github.com/YannikG/annotate-mcp/releases), or [build from source](docs/development/README.md#build-from-source). Compose, versions, updates, and story hosts are in the [installation guide](docs/installation/README.md).

## Connect an agent

Claude Code, for all your projects:

```bash
claude mcp add --scope user --transport http annotate http://127.0.0.1:24173/mcp
```

Cursor, Codex, OpenCode, and the rule that makes each agent use Annotate are on the [agent pages](docs/installation/README.md#agents). Then add the [agent skills](docs/wiki/agent-skills.md) for writing plans and documents.

## Learn more

- The [wiki](https://github.com/YannikG/annotate-mcp/wiki) explains how to review plans and documents, compare revisions, export, and fix common errors.
- The [documentation index](docs/README.md) leads to the design, the development guide, and the contribution guide.
