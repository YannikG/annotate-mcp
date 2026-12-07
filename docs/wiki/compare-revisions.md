# Compare revisions

When a revision has a parent, the line under its title ends with Changes since v{n}. It is on the plan page, the document page, and the review page. It opens a side-by-side comparison of the Markdown, like a source-control diff.

![Comparing v1 and v2 of a plan: the section tree on the left and the Data section side by side](../images/compare-revisions.webp)

## Read the comparison

- Each top-level `#` heading starts a section. Text before the first one is the Preamble.
- The tree on the left marks each section A (added), M (modified), D (deleted), or U (unchanged), with its added and removed line counts. Runs of unchanged sections fold into "N unchanged".
- The right side shows the selected section's Markdown: the older revision on the left, the newer on the right, with line numbers. Changed words are marked, and lines carry `-` and `+`.
- The first changed section opens by default. Pick another in the tree.

From and To in the header compare any two revisions. The address keeps the pair and the section, so a link opens the same view. Back to plan, or Back to document, returns to the page.

## In a review

On a pending review, press `d` with nothing selected to show the changes since the parent revision in place of the text. Press `d` again to go back.
