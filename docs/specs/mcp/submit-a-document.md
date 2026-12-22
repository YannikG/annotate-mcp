---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/14
  - https://github.com/YannikG/annotate-mcp/issues/35
  - https://github.com/YannikG/annotate-mcp/issues/52
  - https://github.com/YannikG/annotate-mcp/issues/37
  - https://github.com/YannikG/annotate-mcp/issues/85
---

# Spec: Submit a document via MCP

## Must

- Accept `annotate_document` and return pending plus a review URL without waiting for the person.
- Require `agent` and `model` on every submit. Refuse and insert nothing when either is missing.
- Accept `previousReviewId` to attach the next revision after changes were requested.
- Accept `edits` instead of the full text on a revision with `previousReviewId`: a list of `oldText` and `newText` applied in order to the newest revision, each `oldText` occurring exactly once in the text the edits before it left, an empty `newText` deleting. The result is stored and reviewed like a full submit.
- Refuse edits and insert nothing when an `oldText` is empty, missing, or occurs more than once, when the parent is not the newest revision, when the edits leave a code fence without its closing line, when they change nothing, when there is no `previousReviewId`, and when the full text is sent as well. Each refusal says what to send instead.
- Accept an optional `title` that sets or changes the document title. Without it, a revised document keeps its title, and a new document takes the summary or its first heading.
- Accept an optional `folder` path, such as `Audits/2026`, on the first revision of a document. Names match existing folders ignoring case, missing folders are created, and the document is filed in the last one. A bad name is refused and inserts nothing. A later revision ignores `folder`.
- Refuse a `title` that names a revision, and insert nothing: `rev` or `revision` with a number or roman numeral (`Rev. 3: …`, `rev-3`, `Revision #3`, `Revision II`), `draft` with a number (`Draft 2`), and `v3` or `Version 2` as the whole title, at its start, or at its end (`v3: …`, `… (v2)`).
- Keep a `title` with a version inside it, such as `OAuth v2 migration` or `TLS version 1.3 rollout`.
- Show only document states beside the document title and on the document list: Review open, Read-only, and Archived.
- Page the document list 20 documents at a time, like the plan list.
- Return `changes_requested` with the feedback from `await_document_review` after the person requests changes.
- Return `read_only` from `await_document_review` when the document is read-only, and refuse a further submit.
- Show Accept in the document review actions, beside Request changes. Accept closes the review without feedback and saves no annotations, then opens the document page.
- Keep Accept unavailable while a draft, an annotation, or a decision fence remains, the same rule as Approve on a plan. Recheck read-only before accepting, and refuse when the document is read-only.
- Return `accepted` from `await_document_review` after the person accepts. The document stays editable, and a submit with that `previousReviewId` adds the next revision.
- Show Accepted for that revision in the revision dropdown. An accepted newest revision leaves no Review open state.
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
- Show an Approve control or an Auto-close control on a document review. Accept is the document's own control.
- Make the document read-only when the person accepts.
- Show a lock control on the document page. Lock and unlock belong to the document review.

## Flow

`annotate_document` → person gets URL → accept, or annotate and request changes, or set read-only → `await_document_review` → `accepted`, `changes_requested`, or `read_only` → resubmit with `previousReviewId` when changes were requested, or later when the person asks after an accept.

## Verification

Call `annotate_document`, open the review URL, and confirm Approve and Auto-close are absent and Accept is present. Add a draft and confirm Accept is disabled; remove it, accept, and confirm the document page opens without Review open, the dropdown shows Accepted, and `await_document_review` returns `accepted`. Lock a block, confirm a changed revision is refused and `annotate_block` writes nothing. Set read-only and confirm `await_document_review` returns `read_only`. On a document of more than 1000 lines, send one edit that changes one line and confirm the changes page shows only that line changed.
