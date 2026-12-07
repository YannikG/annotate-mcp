# Review a plan

The agent sends a plan with `annotate_plan` and gives you a review link. Each revision of the plan gets exactly one review. You decide on that revision; the next round is a new revision with its own review.

![A plan review: the popup over a selected paragraph, the Decisions panel, and a saved comment](../images/review.webp)

## Open the review

- Open the review link from the agent.
- Or open the plan from the dashboard's Pending plans list or from its project, and choose Continue review.

The review page shows Contents on the left, the revision in the middle, and the Decisions and Annotations panels on the right. A story link and acceptance criteria, when the agent sent them, sit above the plan and cannot be annotated.

The button at the right of the top bar switches between the light and the dark theme. The browser remembers the choice.

![The same review in the dark theme](../images/review-dark.webp)

## Mark what should change

Select text in the plan. A popup offers four kinds of annotation:

| Action | Key | What it tells the agent |
| --- | --- | --- |
| Delete | `d` | Remove the selected text. |
| Replace | `r` | Put your text in place of the selection. |
| Insert | `s` | Add your text after the selection. |
| Comment | `c` | A note about the selection. |

Triple-click selects a whole paragraph or list item. Replace, Insert, and Comment open a note field that already has the focus. The popup is the only place that creates annotations. Text you propose in a replacement or an insertion cannot be selected again.

Each annotation shows up in the Annotations panel on the right, with the quoted text. Reply under it, or delete it with the bin icon.

## Drafts

Annotations are drafts until you finish the review. They are saved as you go ("Draft saved") and survive a reload or leaving the page. `u` removes the newest draft.

## Agent notes

A second agent can comment on a whole block with `annotate_block`. Its note shows a bot icon on that heading and in the panel, and starts not accepted. Accept turns it green; click again to undo. Unaccepted agent notes are dropped when you request changes, after a confirm dialog.

## Answer decisions

The agent can ask a question with a `decision` block. It shows as a card in the plan and in the Decisions panel. Answer opens a dialog: pick an option, choose Other and type, or write a free answer for a text question. Previous, Next, and Done move between questions.

Answers go back with the review. A question you leave open is sent as `(unanswered)`.

## Finish the review

- **Request changes.** Your annotations and answers become the feedback. The agent gets `plan_status=rejected`, revises, and submits the next revision with `previousReviewId`.
- **Approve.** The agent gets `plan_status=approved` and may start building. Approve is available only when no annotation is left and the plan has no decision block. A plan that asks a question always goes back with Request changes.

The arrow next to Approve offers Approve and Download report, which also saves the [HTML report](export.md). Tick Auto-close to close the browser tab after you decide. Exit review mode goes to the plan page without deciding.

The review status reads Pending until you decide, then Approved or Changes requested. Plan lists show a pending review as Review open.

## The plan page

![The plan page with the revision dropdown, Continue review, and the More actions menu](../images/plan.webp)

The plan page shows one revision at a time. The dropdown in the header picks another revision, and Changes since v1 opens the [comparison](compare-revisions.md). More actions holds:

- Download report, for an approved revision, and Download Markdown ([export](export.md)).
- Copy plan ID and Copy review ID.
- Archive or Restore. An archived plan leaves the active lists, and the agent cannot add revisions until you restore it.
- Delete. It removes the plan, its reviews, and its pictures.
