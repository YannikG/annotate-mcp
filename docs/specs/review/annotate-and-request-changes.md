---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/10
  - https://github.com/YannikG/annotate-mcp/issues/28
  - https://github.com/YannikG/annotate-mcp/issues/32
---

# Spec: Annotate and request changes

## Must

- Create phrase annotations only from the selection popup (or its keyboard shortcuts).
- Support deletion, replacement, insertion, and comment kinds.
- Open the popup for a whole line or paragraph. A selection that runs into the next block, or that the browser reports on the block element itself, keeps the part in the block where it starts.
- Focus the note textarea when the annotation dialog opens so typing can start without an extra click.
- Persist annotation drafts for a pending review across navigation and reload.
- Submit saved drafts as feedback when the reviewer requests changes.
- Keep Approve unavailable while any annotation remains.

## Must not

- Allow annotating acceptance criteria or story context above the plan.
- Approve a review that still has annotations.
- Discard annotations as part of approval.
- Treat proposed replacement or insertion text as a new selection anchor.

## Flow

Select quote → save annotation draft → request changes → agent receives feedback and revises with `previousReviewId`.

## Verification

On a pending review, triple-click a paragraph and confirm the popup opens for that paragraph. Add one annotation of each kind, reload, confirm drafts remain, request changes, and confirm the agent wait result includes the feedback.
