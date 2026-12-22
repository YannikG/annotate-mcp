# MCP tools

These are the tools the agent calls. You mostly see their results: a new revision, a review link in the chat, or the agent going back to work after your review. The [agent skills](agent-skills.md) teach an agent to use them well.

## Plans

| Tool | What you notice |
| --- | --- |
| `annotate_plan` | A new plan, or a new revision when the agent sends `previousReviewId`. The agent should paste you the review link. |
| `await_plan_review` | The agent waits for your decision. It gets `plan_status=approved`, or `plan_status=rejected` with your feedback. |
| `archive_plan` | A finished plan leaves the active lists, as Archive does in the page. |

## Documents

| Tool | What you notice |
| --- | --- |
| `annotate_document` | A new document, or a new revision. There is no approval; you accept a revision instead. |
| `await_document_review` | The agent waits until you accept, request changes, or make the document read-only. It gets `accepted`, `changes_requested`, or `read_only`. |
| `archive_document` | A document leaves the active list, as Archive does in the page. |

## Shared

| Tool | What you notice |
| --- | --- |
| `get_plan_markdown_guide` | Nothing. The agent reads which Markdown the page can show: diagrams, tables, decision blocks, stored images, numbered references. |
| `add_image` | A picture the agent can show in its next revision. See [images and diagrams](images-and-diagrams.md). |
| `list_revision_blocks` / `read_revision_block` | Nothing. The agent reads the stored blocks of a revision by block key. For a document, each block says whether it is locked. |
| `annotate_block` | A reviewing agent comments on one whole block of a pending review. The note shows a bot icon and starts not accepted. |

## What the agent sends

- `agent` and `model` are required on every submit. They show in the line under the title and on the dashboard.
- `cwd`, the agent's working directory, picks the project. A later revision must come from the same folder.
- `plan` or `document` is the full Markdown. On a later revision the agent can send `edits` instead: pairs of `oldText` and `newText` that change the newest revision, each `oldText` occurring exactly once. You still review the whole new revision and its diff. An edit that does not apply stores nothing, and the agent is told what to fix.
- `summary` sets a plan's title. Without it, the first heading is the title.
- `title` sets a document's title. It must name the topic, not a revision: "Rev. 3" or "v2" in it is refused.
- `folder`, such as `Audits/2026`, files a new document in that folder.
- `storyUrl` and `acceptanceCriteria` show above a plan. A story link must be on a [trusted host](../installation/README.md#story-hosts).

Wire the agent from the [Agents](../installation/README.md#agents) table on the installation guide. Each agent page has the rule that makes it call `annotate_plan`.
