# MCP tools

You mostly see the results: a new revision, a review URL in chat, or feedback after you request changes.

| Tool | What you notice |
| --- | --- |
| `annotate_plan` | A new plan or revision shows up, and the agent should paste you a review link. |
| `annotate_document` | A new document or revision shows up, and the agent should paste you a review link. There is no approval; you accept a revision instead, and the document stays editable. The title stays the same across revisions unless the agent sends a new `title`, and a title with a revision number in it is refused. A `folder` path such as `Audits/2026` files a new document in that folder, creating it if needed; later revisions leave the document where you put it. |
| `await_document_review` | The agent is blocked until you accept, request changes, or set the document read-only. It gets `accepted`, `changes_requested`, or `read_only`. |
| `archive_document` | A document leaves the active list, same idea as archive in the UI. |
| `await_plan_review` | The agent is blocked on your decision for that review. |
| `archive_plan` | A finished plan leaves the active lists, same idea as archive in the UI. |
| `get_plan_markdown_guide` | The agent calls it before a plan with diagrams, tables, decision fences, stored images, or numbered references. |
| `add_image` | Stores a picture on a plan or a document. The same bytes come back as the existing image. A new version has to be asked for. |
| `list_revision_blocks` / `read_revision_block` | Lets the agent inspect stored blocks on a revision by block key. |
| `annotate_block` | A reviewing agent comments on one whole block of a pending review. The note starts not accepted. |

## References, figures, and tables

An agent can number its sources, figures, and tables IEEE style. It cites with `[^key]` and defines each source once on a `[^key]: entry` line, usually at the end. You see `[1]`, `[2]` in the text, numbered by first citation, and a References list at the end of the plan or document; a click on a number scrolls there. A `Figure:` line after a picture or a diagram reads `Fig. 1.` below it, a `Table:` line before a table reads `TABLE I` above it, and `[@fig:key]` or `[@tab:key]` in the text reads `Fig. 1` or `Table I`. The HTML report and the Markdown download show the same numbers.

You can annotate citations, captions, and the entries in the References list like any other text. A citation without a definition, or a cross-reference without a caption, is refused before you see it. A definition nothing cites still shows, marked Not cited, and the agent gets a warning.

The [agent skills](agent-skills.md) teach an agent how to use these tools well.

Wire the agent from the [Agents](../installation/README.md#agents) table on the installation guide. Paste-in rules live on each agent page linked from there.
