---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/10
  - https://github.com/YannikG/annotate-mcp/issues/83
---

# Spec: Review a revision

## Must

- Create exactly one review per revision.
- Keep statuses pending, approved, and changes_requested.
- Let the reviewer continue a pending review from the plan page.
- On request changes, return feedback to the waiting agent.
- Keep the review page interactive for a large plan: the plan text reaches the browser about once, not once per rendered part.

## Must not

- Attach a second review to the same revision.
- Send the whole plan text again for each block, list item, or annotated span.
- Let the agent treat a pending review or changes requested (`plan_status=rejected`) as approval to implement.

## Flow

Agent submits revision → review is pending → person decides → agent gets approved or changes requested (`plan_status=rejected`) with feedback.

## Verification

Submit a plan via MCP, open the review URL, approve once, confirm `await_plan_review` returns approved. Repeat on a second revision after changes requested and confirm a new review id.
