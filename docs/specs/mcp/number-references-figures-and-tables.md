---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/39
---

# Spec: Number references, figures, and tables

## Must

- Read `[^key]` as a citation and a top-level paragraph whose first line starts with `[^key]:` as reference definitions, one entry per such line. Inside a quote or a details block that line stays ordinary text.
- Number references `[1]`, `[2]` by first citation, and list them in a References section at the end: cited entries by number, then entries nothing cites as Not cited. Bare http and https URLs in an entry are links.
- Read `Figure: <caption> {#fig:key}` right after an image paragraph or a mermaid fence as that figure's caption, shown below it as `Fig. n.` and the caption.
- Read `Table: <title> {#tab:key}` right before a table as its title, shown above it as `TABLE I` and the title. The `{#...}` label is optional on both.
- Show `[@fig:key]` as `Fig. n` and `[@tab:key]` as `Table <Roman>`, each linking to its target; a citation links to its entry.
- Refuse `annotate_plan` and `annotate_document` when a citation has no definition, a cross-reference has no caption, a reference key is defined twice, or a label is used twice. Name the key and insert nothing.
- Treat `[^…]` as plain text while the revision has no reference definition, and `[@fig:…]` or `[@tab:…]` as plain text while it has no caption, so text such as a regex `[^a-z]` is never refused.
- Add a warning line to the submit result for each definition nothing cites, and still accept the revision.
- Show the same numbers on the page, in the HTML report, and in the Markdown export. The export writes the numbers and captions as shown and moves the definitions to a `## References` list at the end.
- Keep every marker, caption prefix, label, and definition prefix as source text, so annotations keep Markdown source offsets. Entries in the References list are annotatable.
- List References last in the Contents nav.

## Must not

- Change the rendering, the blocks, or the export of a revision that does not use this syntax.
- Split a paragraph or change a block's span or kind, so stored block keys and annotation ordinals stay valid.
- Attach a caption that is not the next sibling of its figure or table.
- Render reference definitions in place.

## Flow

The agent writes `[^key]`, `[^key]:` lines, `Figure:` and `Table:` captions, and `[@fig:key]` / `[@tab:key]` → `annotate_plan` or `annotate_document` validates them → the page, the report, and the export show the numbers.

## Verification

Submit a plan with two references, a figure, a table, and cross-references; confirm `[1]`, `[2]`, `Fig. 1`, `Table I`, the captions, and the References list, and that a click on `[1]` scrolls to its entry. Submit a citation without a definition and confirm the refusal names the key and no plan is created. Submit an uncited definition and confirm the warning. Download the Markdown and confirm the same numbers.
