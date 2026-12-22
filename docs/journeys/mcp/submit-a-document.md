---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/14
  - https://github.com/YannikG/annotate-mcp/issues/52
  - https://github.com/YannikG/annotate-mcp/issues/37
  - https://github.com/YannikG/annotate-mcp/issues/85
---

# Submit a document via MCP

As an agent, I submit a document revision, give the person the review URL, and wait. I change the document only after they request changes. Accepted means the revision is done and the document stays editable. Read-only means I stop.

## Steps

1. Call `annotate_document` with Markdown, `agent`, and `model` (and `previousReviewId` when revising). A revision with a small change sends `edits` against the newest revision instead of the full Markdown. Pass `title` to name the topic; it stays across revisions and never carries a revision number. Pass `folder`, such as `Audits/2026`, on the first revision to file the document in that folder.
2. Send the review URL to the person.
3. Call `await_document_review` with that review id.
4. Revise when the result is `changes_requested`. When the result is `accepted`, submit again only when the person asks. Stop when the result is `read_only`.

Spec: [docs/specs/mcp/submit-a-document.md](../../specs/mcp/submit-a-document.md)
