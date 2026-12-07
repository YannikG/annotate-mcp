---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/38
  - https://github.com/YannikG/annotate-mcp/issues/39
---

# Spec: Download a revision as Markdown

## Must

- Offer Download Markdown in the More actions menu of the plan page and the document page, for the selected revision, whatever its review status, right after Download report.
- Without a stored image (`annotate-image:{id}/{n}`) in the revision, save `plan.md` or `document.md`, UTF-8 without a BOM, as `text/markdown`. Without references, captions, or cross-references it is the stored revision Markdown byte for byte.
- With stored images, save `plan.zip` or `document.zip` (`application/zip`). It holds `plan.md` or `document.md` and one `images/{imageId}-v{n}.{ext}` per stored image version, with the extension from its media type (`png`, `jpg`, `gif`, `webp`).
- In that Markdown, rewrite each stored image destination to its relative `images/…` path and change nothing else, apart from the numbering below.
- When the revision numbers references, figures, or tables, write the numbers the page shows: `[n]` for a citation, `Fig. n` or `Table II` for a cross-reference, `Fig. n.` or `TABLE I.` before a caption, and the definitions as a `## References` list at the end ([number references, figures, and tables](../mcp/number-references-figures-and-tables.md)).
- Show a failed download as an alert under the page header.

## Must not

- Include annotations, replies, decision answers, or review status.
- Rewrite an `annotate-image:` reference that is not an image destination, such as one quoted in a code fence.
- Wait for approval, or replace Download report.

## Flow

Plan or document page → revision dropdown → More actions → Download Markdown → `.md`, or `.zip` when the revision has stored images.

## Verification

Submit a plan without images, open its page while the review is still pending, and choose Download Markdown. The saved `plan.md` equals the submitted text byte for byte. Add an image with `add_image`, submit a revision that shows it, and download again. `plan.zip` holds `plan.md` and `images/{imageId}-v1.png`, and the image in `plan.md` points at that file.
