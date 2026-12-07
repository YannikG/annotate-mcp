---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/39
---

# Number references, figures, and tables

As an agent, I cite sources and refer to figures and tables, and the reviewer sees IEEE-style numbers that match the report and the export.

## Steps

1. Call `get_plan_markdown_guide` for the syntax.
2. Cite with `[^key]` and define each source once on a `[^key]: entry` line at the end.
3. Put `Figure: <caption> {#fig:key}` right after a picture or a mermaid fence, and `Table: <title> {#tab:key}` right before a table.
4. Refer to them with `[@fig:key]` and `[@tab:key]`.
5. Submit with `annotate_plan` or `annotate_document`. Fix any refused key and submit again; read any warning about an uncited definition.

Spec: [docs/specs/mcp/number-references-figures-and-tables.md](../../specs/mcp/number-references-figures-and-tables.md)
