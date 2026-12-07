# Markdown for Annotate

`get_plan_markdown_guide` returns the exact syntax the review page renders. Call it before you use anything below and follow it. This file only says when each feature is worth using. Plans and documents use the same Markdown.

## Essentials

- Blank lines separate blocks. Each top-level block gets a key that later revisions reuse, and a reviewer annotates text inside blocks. Short blocks with one point each are easier to review.
- Headings split the text into sections. Block keys follow sections, and a document lock covers a heading and everything up to the next heading.
- Use pipe tables for comparisons, task lists for steps, `<details>` to fold long material, and `diff` or `patch` fences for code changes. Any other HTML tag stays plain text.

## Mermaid

A `mermaid` fence renders as a diagram the reviewer can enlarge. Use it for flows, sequences, states, and component layouts. Prefer it over a picture of a diagram: the source stays readable and diffs between revisions.

## Stored images

Use a stored image for a screenshot or any picture that a table or a Mermaid diagram cannot show.

1. Call `add_image` with `contentBase64` and `mediaType` (`image/png`, `image/jpeg`, `image/gif`, or `image/webp`), and with `planId` or `documentId`, not both.
2. Paste the returned `reference` as the image target: `![alt](annotate-image:{id}/{version})`.
3. Never put base64 or a file path in the Markdown.

- The Plan ID or Document ID exists only after the first submit, and a first revision that names a stored image is refused. Submit the text, add the image, then revise.
- The same bytes return the existing image with `created: false`.
- A changed picture is a new version: pass its `imageId` and `newVersion` true, then cite the new version. Different bytes without `newVersion` are refused.
- A submit that names an image or version that does not exist is refused.

## Decision fences

A decision fence asks the person one question on the review page, as a choice or a free-text answer.

- Use one for a choice that is expensive to undo and belongs to the person: a data model, a public interface, a storage engine, dropping a feature, a cost or a risk they must own.
- Do not use one for something you can look up or decide yourself and reverse cheaply. Make that call and say so in the text.
- A plan with any decision fence cannot be approved, and a document with one cannot be accepted. Every fence costs one round of changes requested, so ask everything you need in the same revision.
- Answers come back under `### Decisions`. In the next revision, replace each answered fence with the decision written as plain text. Keep a fence only while its question is still open.
- Each fence id appears once in the text.

## References, figures, and tables

Numbering is opt-in. It is worth it for a larger plan or document that rests on outside sources (standards, papers, vendor documentation, measurements), or that refers to several figures or tables from the text. Skip it for a short plan.

- Cite a source in the text and define it once, usually at the end. The page numbers sources by first citation and lists them under References.
- A caption after an image or a Mermaid fence numbers it as a figure; a caption before a table numbers the table. The text can refer to both by key.
- Once the revision has a definition, a citation without one refuses the submit; once it has a caption, a cross-reference without one does too. Without any definition or caption, `[^…]` and `[@…]` stay plain text. A definition nothing cites only adds a warning to the result.

The guide has the exact form of citations, definitions, captions, and cross-references.
