---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/41
---

# Spec: Compare revisions side by side

## Must

- Serve `/plans/{id}/changes` and `/documents/{id}/changes`, with the query values `from` and `to` (revision numbers) and `section` (the 1-based section in the tree).
- Default `to` to the newest revision, and `from` to the parent of `to`. When `to` has no parent, `from` is `to` and every section is unchanged.
- Show Not found when the plan or document does not exist, or `from` or `to` is not the number of one of its revisions. A `section` outside the tree falls back to the default.
- Offer View changes as a secondary button in the page header of the plan page and the document page, after the revision dropdown, and on the review page before Exit review mode, whenever the revision is 2 or later. It opens the changes page with `to` set to that revision.
- Split each revision at its top-level level-1 headings (`#` or a `===` title). Text before the first one is a Preamble section; a Preamble of only blank lines is left out.
- Match sections in this order: the Preamble to the Preamble; heading text, exactly, in order, so a repeated heading pairs with its next namesake; then, for a renamed heading, the unmatched section sharing the most stored block keys; then the most block content hashes. A section left over is Added (newer) or Deleted (older).
- Mark a matched section Unchanged when every line, ignoring trailing blank lines and line endings, is the same, otherwise Modified.
- List the sections in the newer revision's order, a deleted section after the section that preceded it in the older one. Each entry shows a letter marker (A, M, D, U), the heading, and the added and removed line counts; a modified line counts once on each side.
- Fold each run of unchanged sections into one "N unchanged" group, open when it holds the selected section.
- Make each tree entry a link to its `section`, with `aria-current` on the selected one. Select the first changed section by default, or the first section when nothing changed.
- Show the selected section as Markdown source in two columns, old and new, one row per line pair, with each side's line number in its revision, an empty cell opposite an added or removed line, and the changed words of a modified line marked (`del` on the old side, `ins` on the new). Whitespace counts.
- Choosing From or To in the header navigates to that pair and drops `section`.
- Use the `--editor-*` tokens, in light and dark.

## Must not

- Render the Markdown as HTML on this page, or offer annotation there.
- Use colour as the only signal: lines carry `-` and `+` markers and the tree carries letters.
- Keep a Changes panel under the revision on the plan, document, or revision page.

## Flow

Plan, document, or review page → View changes → `/…/changes?to=n` → tree and diff of the first changed section → another section or another From and To.

## Verification

Submit a plan with two sections, then a second revision that changes one word in one section and adds a third. Open the plan and choose View changes. The tree marks the edited section M and the new one A and folds the untouched one into "1 unchanged". The edited section shows on the right with the old word marked on the left and the new word on the right.
