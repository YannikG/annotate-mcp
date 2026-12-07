# Export

A revision can leave Annotate in two forms: an HTML report to read or share, and the Markdown the agent sent. Both are in the More actions menu of the plan page and the document page and save the revision you are reading.

## HTML report

Download report saves `plan.html` or `document.html`: one standalone file with the revision that opens without Annotate running.

- Mermaid diagrams are drawn, and Enlarge opens them in a viewer inside the file.
- Stored pictures are included and centered, without a viewer.
- Numbered references, figures, and tables match the page.

On a plan, Download report is offered for an approved revision. Approve and Download report, behind the arrow next to Approve, does both in one step. On a document it is always offered.

## Markdown

Download Markdown saves the revision as the agent wrote it, without annotations, replies, answers, or review status. It works before the review is finished.

- Without stored pictures, you get `plan.md` or `document.md`.
- With stored pictures, you get `plan.zip` or `document.zip`: the Markdown plus an `images/` folder, and the image links point into that folder.
- When the revision uses [references, figures, or tables](references-figures-and-tables.md), the numbers are written as the page shows them, and the sources move to a `## References` list at the end.

If a download fails, an alert shows under the page header.
