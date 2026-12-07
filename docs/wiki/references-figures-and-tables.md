# References, figures, and tables

An agent can number its sources, figures, and tables in IEEE style. You read the numbers; the agent writes keys.

![A table with its numbered title and the References list at the end of a document](../images/references.webp)

## What you see

- A citation reads `[1]`, `[2]`, numbered by first use. A click on the number scrolls to its entry.
- A References list closes the plan or document. It is also the last entry in Contents.
- A figure caption reads `Fig. 1.` below the picture or diagram.
- A table title reads `TABLE I` above the table.
- A cross-reference in the text reads `Fig. 1` or `Table I` and links to its figure or table.

You can annotate citations, captions, and the entries in the References list like any other text.

## What the agent writes

```markdown
Caching cuts latency [^cache]. [@fig:flow] shows the flow and [@tab:cost] the cost.

![Request flow](annotate-image:{id}/1)

Figure: Request flow {#fig:flow}

Table: Monthly cost {#tab:cost}
| Store | Cost |
| --- | --- |
| SQLite | 0 |

[^cache]: Example Systems Group, "Caching at scale," in Proc. SysConf, 2020. https://example.com/caching
```

- `[^key]` cites a source. Each source is defined once on a line that starts with `[^key]:`, usually at the end.
- `Figure:` goes right after a picture or a Mermaid diagram. `Table:` goes right before a table. The `{#fig:key}` or `{#tab:key}` label is only needed for a cross-reference.
- `[@fig:key]` and `[@tab:key]` refer to a labelled figure or table.

A citation without a definition, or a cross-reference without a caption, is refused before you see the revision. A definition that nothing cites is still listed, marked Not cited, and the agent gets a warning.

The [HTML report and the Markdown download](export.md) show the same numbers as the page.
