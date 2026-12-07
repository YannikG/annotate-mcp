# Markdown for Annotate

This is a short copy of `annotate-mcp-plan/references/markdown.md`. A skill is installed and loaded as one folder, so this skill cannot rely on a file in the other one.

`get_plan_markdown_guide` returns the exact syntax the review page renders. Call it before you use anything below and follow it.

## Essentials

- Blank lines separate blocks. Each top-level block gets a key that later revisions reuse. Short blocks with one point each are easier to review.
- Headings split the text into sections, and a lock covers one heading and everything up to the next heading. Keep sections small enough that a lock covers only what the person wants frozen.
- Use pipe tables for comparisons, `<details>` to fold long material, and `diff` or `patch` fences for code. Any other HTML tag stays plain text.

## Mermaid

A `mermaid` fence renders as a diagram the reviewer can enlarge. Prefer it over a picture of a diagram.

## Stored images

1. Call `add_image` with `contentBase64`, `mediaType` (`image/png`, `image/jpeg`, `image/gif`, or `image/webp`), and `documentId`.
2. Paste the returned `reference` as the image target: `![alt](annotate-image:{id}/{version})`.
3. Never put base64 or a file path in the Markdown.

The Document ID exists only after the first submit, and a first revision that names a stored image is refused. The same bytes return the existing image. A changed picture needs its `imageId` and `newVersion` true. A read-only document refuses new images.

## Decision fences

A decision fence asks the person one question. Use it only for a choice that is expensive to undo and belongs to the person. A document with any decision fence cannot be accepted, so every fence costs one round. In the next revision, replace each answered fence with the decision as plain text.

## References, figures, and tables

Numbering is opt-in. Use it when the document rests on outside sources (standards, papers, vendor documentation, measurements) or refers to several figures or tables from the text. Once the document has a definition, a citation without one refuses the submit; once it has a caption, a cross-reference without one does too. Without any definition or caption, `[^…]` and `[@…]` stay plain text. The guide has the exact form.
