# Annotate

A short plan is enough when the change is small. A bigger feature is a different job. The agent writes a plan, you send it back, it revises, you switch to another task, and the only record is the chat. Annotate is an MCP server and a GUI for that loop. The agent submits the plan as Markdown. You read one revision, compare it with the one before, mark what you want different, and the review goes back to the agent. Older revisions stay.

The idea is close to [opencode-annotate](https://github.com/frontendxlab/opencode-annotate): a proper place to look at what an agent produced and send feedback. Annotate speaks MCP, so the client can be Claude Code, Codex, Cursor, OpenCode, or another agent that can call an MCP server. The model provider does not matter.

Use as much of it as you want. Open it when you want a better place to read a plan than the transcript. Stay with it when a feature needs many rounds and you want the revisions and the feedback in one project.

## Start

[Install the server](../installation/README.md) from the published Docker image, then pick your agent from the [Agents](../installation/README.md#agents) table on that page. If `docker pull` fails with `denied` or `not found`, no release has been tagged yet, and the [development guide](../development/README.md#build-from-source) builds it from a clone.

People changing Annotate start at the [development guide](../development/README.md). Issues and pull requests are in the [contribution guide](../contributing/README.md).

## Use the product

- [How a review works](how-a-review-works.md)
- [Annotating a plan](annotating-a-plan.md)
- [Projects and plans](projects-and-plans.md)
- [Dashboard](dashboard.md)
- [Decision fences](decision-fences.md)
- [MCP tools](mcp-tools.md)
- [Agent skills](agent-skills.md)
