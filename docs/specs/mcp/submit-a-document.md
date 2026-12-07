---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/14
  - https://github.com/YannikG/annotate-mcp/issues/35
---

# Spec: Submit a document via MCP

## Must

- Accept `annotate_document` and return pending plus a review URL without waiting for the person.
- Require `agent` and `model` on every submit. Refuse and insert nothing when either is missing.
- Accept `previousReviewId` to attach the next revision after changes were requested.
- Accept an optional `title` that sets or changes the document title. Without it, a revised document keeps its title, and a new document takes the summary or its first heading.
- Refuse a `title` that names a revision, such as `Rev. 3: …`, `Revision 2`, `v3`, or `Version 2`, and insert nothing.
- Show only document states beside the document title and on the document list: Review open, Read-only, and Archived.
- Page the document list 20 documents at a time, like the plan list.
- Return `changes_requested` with the feedback from `await_document_review` after the person requests changes.
- Return `read_only` from `await_document_review` when the document is read-only, and refuse a further submit.
- Refuse a submit that changes or removes a locked heading, or the text under it until the next heading, and insert nothing.
- Scope a heading lock by block order, not heading text. A later heading with the same text starts a separate section.
- Ignore document locks that are absent from the revision named by `previousReviewId`.
- Show `locked: true` or `locked: false` from `list_revision_blocks` for a document revision. Text under a locked heading is `locked: true`.
- Refuse `annotate_block` on a locked heading, on the text under it, or on a read-only document.
- Selecting a locked heading, or the text under it, shows a toast and does not open the annotation popup.
- Tint a locked heading and the text under it as one section, with a Locked chip at the heading, in the document review. The text keeps full contrast.
- Refuse `await_plan_review` for a document review, and `await_document_review` for a plan review.
- Show the revision dropdown on the document page, in the page header, and open an older revision at `/documents/{id}/revisions/{revisionId}`.
- Show Exit review mode in the document review heading, beside the status. It opens the document.
- Download the selected document revision from the document page header as standalone HTML. A download failure shows an alert.
- Confirm archive, restore, and permanent delete before changing the document.
- Recheck read-only before saving a draft or requesting changes from an already open review.
- Show the parent diff for a document revision when the reviewer uses the diff shortcut.

## Must not

- Return `approved` for a document.
- Retitle a document from the summary or the first heading of a later revision.
- Show a revision's review status beside the document title or on the document list. It stays in the revision dropdown.
- Treat `archive_document` as a way to submit a new revision.
- Show an Approve control or an Auto-close control on a document review.
- Show a lock control on the document page. Lock and unlock belong to the document review.

## Flow

`annotate_document` → person gets URL → annotate, then request changes, or set read-only → `await_document_review` → `changes_requested` or `read_only` → optional resubmit with `previousReviewId` when changes were requested.

## Verification

Call `annotate_document`, open the review URL, and confirm Approve is absent. Lock a block, confirm a changed revision is refused and `annotate_block` writes nothing. Set read-only and confirm `await_document_review` returns `read_only`.
