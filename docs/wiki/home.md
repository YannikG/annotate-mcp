# Annotate

Annotate is an MCP server with a web page for reviewing what a coding agent writes. The agent sends a plan or a document as Markdown. You read it, mark what should change, and send the review back. The agent revises, and every earlier revision stays where it was.

![A plan review with the annotation popup open and a saved comment in the Annotations panel](../images/review.webp)

A plan is something you approve before the agent builds it. A document, such as an audit or a report, stays open across many rounds, and you accept a revision instead of approving it. Both live in a project, one per working directory.

Annotate speaks MCP, so the agent can be Claude Code, Codex, Cursor, OpenCode, or any other client that can call an MCP server. The idea is close to [opencode-annotate](https://github.com/frontendxlab/opencode-annotate).

## Quick start

1. Run the server from the Docker image:

   ```bash
   docker run -d --name annotate --restart unless-stopped --read-only --tmpfs /tmp \
     -p 127.0.0.1:24173:24173 -v annotate-data:/data \
     ghcr.io/yannikg/annotate-mcp:latest
   ```

2. Connect your agent. For Claude Code:

   ```bash
   claude mcp add --scope user --transport http annotate http://127.0.0.1:24173/mcp
   ```

3. Ask the agent for a plan. It calls `annotate_plan` and gives you a review link. Everything it sent is also at http://127.0.0.1:24173.

The [installation guide](../installation/README.md) covers Compose, updates, story hosts, and the setup for each agent, including the rule that makes the agent use Annotate. Then add the [agent skills](agent-skills.md).

## Guides

- [Review a plan](review-a-plan.md): annotate, answer decisions, request changes or approve.
- [Review a document](review-a-document.md): accept, lock sections, make it read-only, use folders and drag documents into them.
- [Images and diagrams](images-and-diagrams.md): stored pictures and Mermaid diagrams.
- [References, figures, and tables](references-figures-and-tables.md): numbered sources and captions.
- [Compare revisions](compare-revisions.md): what changed since the last round.
- [Export](export.md): the HTML report and the Markdown download.
- [Dashboard and projects](dashboard.md): the start page and the project pages.
- [Search](search.md): jump to any project, plan, or document with Cmd+K or Ctrl+K.
- [Agent skills](agent-skills.md): teach the agent to write for Annotate.
- [MCP tools](mcp-tools.md): what each tool does.
- [Troubleshooting](troubleshooting.md): common errors and what to do.

People changing Annotate start at the [development guide](../development/README.md). Issues and pull requests are in the [contribution guide](../contributing/README.md).
