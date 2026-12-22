---
name: annotate-mcp-plan
description: Use when you submit a plan to Annotate for a person to approve before you implement it (annotate_plan, then await_plan_review), revise a rejected plan with previousReviewId, read review feedback and decision answers, or comment on a pending review with annotate_block. For audits, reports, and concepts that stay open across many rounds, use annotate-mcp-document instead.
---

# Annotate plans

A plan is Markdown that a person approves before you implement it. Each submit stores one revision with one review.

## Submit

1. Write the plan. Before you use diagrams, tables, decision fences, stored images, or numbered references, call `get_plan_markdown_guide`. It is the syntax reference. [references/markdown.md](references/markdown.md) says when each one is worth it.
2. Call `annotate_plan` with `plan`, `agent` (your product, for example Claude Code), and `model` (your exact model id). Send `agent` and `model` on every call. Send `cwd`, the project folder; plans are grouped by it. Send `summary`: on the first revision it becomes the plan title, otherwise the first heading does.
3. The result has `plan_status=pending`, a Review ID, a Plan ID, the revision number, and a Review URL. Send the Review URL to the user before you wait.
4. Call `await_plan_review` with `reviewId`. `plan_status=pending` is normal; call it again with the same id.
5. Do not implement anything until `plan_status=approved`.

## Results

- `plan_status=approved`: go ahead. The result repeats the Plan ID.
- `plan_status=rejected`: the person requested changes. The text under `## User feedback` is all of it; there is nothing else to fetch. Revise, then call `annotate_plan` once with `previousReviewId` set to that review id. For a small change, send `edits` (`oldText` and `newText` pairs) instead of the whole `plan`. Follow [references/revision-checklist.md](references/revision-checklist.md).
- `unknown or expired reviewId`: submit the plan again.
- The plan or its project is archived: ask the user what to do and do not submit until they answer.

## Reading feedback

- Each entry is numbered. A phrase edit is one of these, followed by `{id="…" by="user" at="…"}`:
  - `{--text--}}` delete the text.
  - `{~~old~>new~~}}` replace old with new.
  - `After {==anchor==}}, insert {++text++}}` insert after the anchor.
  - `{==text==}}{{>>comment<<}}` a comment on the text.
- A `from:` line names the author. `- ` lines under it are replies.
- `blockId: <key>` followed by text is a note on a whole block.
- `### Decisions` lists `- <id>: <answer>` for each decision fence, or `(unanswered)`.

## Stored images

`add_image` needs a Plan ID, and a first revision that names a stored image is refused. Submit the text first, call `add_image`, then paste the returned `reference` into the next revision. Details in [references/markdown.md](references/markdown.md).

## Other tools

- `list_revision_blocks` and `read_revision_block` take a `revisionId`. A review id does not work, and no submit or wait result returns a revision id, so ask the user for it.
- `annotate_block` adds a note on one whole block of a pending review, with `reviewId`, `blockId`, and `comment`. Use it when you review someone else's plan. The note starts not accepted, and the person may drop it.
- `archive_plan` with `planId` only takes a finished plan off the active lists. It never replaces a draft; a new variant is `annotate_plan` with `previousReviewId`.
