---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/10
  - https://github.com/YannikG/annotate-mcp/issues/85
---

# Spec: Submit a plan via MCP

## Must

- Accept `annotate_plan` and return pending plus a review URL without waiting for the decision.
- Require `agent` and `model` on every submit; refuse and insert nothing when either is missing.
- Accept `previousReviewId` to attach the next revision after changes were requested.
- Accept `edits` instead of the full text on a revision with `previousReviewId`: a list of `oldText` and `newText` applied in order to the newest revision, each `oldText` occurring exactly once in the text the edits before it left, an empty `newText` deleting. The result is stored and reviewed like a full submit.
- Refuse edits and insert nothing when an `oldText` is empty, missing, or occurs more than once, when the parent is not the newest revision, when the edits leave a code fence without its closing line, when they change nothing, when there is no `previousReviewId`, and when the full text is sent as well. Each refusal says what to send instead.
- Return a stored decision from `await_plan_review` after restart when the review is already decided.

## Must not

- Treat `archive_plan` as a way to submit a new revision or variant.
- Instruct the agent to implement while status is pending or changes requested (`plan_status=rejected`).

## Flow

`annotate_plan` → person gets URL → `await_plan_review` → approved or changes requested (`plan_status=rejected`) with feedback → optional resubmit with `previousReviewId`.

## Verification

Call `annotate_plan` without `model` and confirm refusal. Call with both fields, open the URL, decide, and confirm `await_plan_review` matches. After changes requested, resubmit with `previousReviewId` and confirm revision number increments. Resubmit with one edit and no `plan`, and confirm the new revision is the previous text with that one change; send an `oldText` that occurs twice and confirm nothing is stored.
