---
name: annotate-mcp-document
description: Use when you submit a long-lived document to Annotate for review, such as an audit, report, analysis, or concept (annotate_document, then await_document_review), choose its title or folder, revise it with previousReviewId, or handle accepted, changes_requested, read_only, and locked sections. For a plan that needs approval before you implement it, use annotate-mcp-plan instead.
---

# Annotate documents

A document is Markdown that stays open across many rounds. It has no approval: the person accepts a revision, requests changes, or sets the document read-only. Each submit stores one revision with one review.

## Submit

1. Write the document. Before you use diagrams, tables, decision fences, stored images, or numbered references, call `get_plan_markdown_guide`. It is the syntax reference for documents too. [references/markdown.md](references/markdown.md) says when each one is worth it.
2. Call `annotate_document` with `document`, `agent` (your product, for example Claude Code), `model` (your exact model id), and `title`. Send `agent` and `model` on every call. Send `cwd`, the project folder. Send `summary`, one line on this revision.
3. On the first revision only, `folder` files the document in the project's library, for example `Audits/2026`. Names match existing folders ignoring case, and missing folders are created. Later revisions ignore it; the person moves the document from then on.
4. Send the Review URL from the result to the user, then call `await_document_review` with `reviewId`. A pending result is normal; call it again with the same id.

## Title

- The title names the topic and stays the same across revisions. Pick it once, for example `Payment retries audit`, and keep it.
- Never put a revision or version number in it. `Rev. 3`, `rev-3`, `Revision II`, and `Draft 2` are refused anywhere in the title, and `v2` or `Version 2` as the whole title, at its start, or at its end. A version that is part of the topic, as in `OAuth v2 migration`, is kept.
- Send `title` on the first revision. Without it the summary or the first heading becomes the title, unchecked.
- Leave `title` out of later revisions. Send it again only when the topic itself changes.

## Results

- `accepted`: the review is closed and the document stays editable. Do not submit again unless the user asks; then use that review id as `previousReviewId`.
- `changes_requested`: the text under `## User feedback` is all of it: numbered phrase edits in `{-- --}}`, `{~~ ~> ~~}}`, `{++ ++}}`, and `{== ==}}{{>> <<}}` marks, `blockId:` notes, and answers under `### Decisions`. Revise, then call `annotate_document` once with `previousReviewId` set to that review id. For a small change, send `edits` (`oldText` and `newText` pairs) instead of the whole `document`. Follow [references/revision-checklist.md](references/revision-checklist.md).
- `read_only`: do not submit. Ask the user before changing anything. A submit to a read-only document is refused.
- The document or its project is archived: ask the user what to do and do not submit until they answer.

There is no `approved` for a document.

## Locked sections

The person can lock a heading during review. The lock covers the heading and every block up to the next heading. The next revision must keep that section exactly: same heading text, same blocks in the same order, under the same parent headings. Otherwise the submit is refused with `A locked block was changed.` The feedback does not list locks. If that refusal comes back, copy the locked sections unchanged from the previous revision, or ask the user which sections are locked.

## Other tools

- `add_image` takes `documentId`. A first revision that names a stored image is refused, so submit the text first. See [references/markdown.md](references/markdown.md).
- `list_revision_blocks` shows `locked: true` or `locked: false` for each block of a document revision. It and `read_revision_block` take a `revisionId`; a review id does not work, and no result returns a revision id, so ask the user for it.
- `annotate_block` is refused on a locked block and on a read-only document.
- `archive_document` with `documentId` only takes the document off the active list. It never submits a revision.
