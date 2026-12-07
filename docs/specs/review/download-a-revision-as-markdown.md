---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/38
---

# Spec: Download a revision as Markdown

## Must

- Offer Download Markdown in the More actions menu of the plan page and the document page, for the selected revision, whatever its review status.
- Without a stored image (`annotate-image:{id}/{n}`) in the revision, save `plan.md` or `document.md`: the stored revision Markdown byte for byte, UTF-8 without a BOM, as `text/markdown`.
- With stored images, save `plan.zip` or `document.zip` (`application/zip`). It holds `plan.md` or `document.md` and one `images/{imageId}-v{n}.{ext}` per stored image version, with the extension from its media type (`png`, `jpg`, `gif`, `webp`).
- In that Markdown, rewrite each stored image destination to its relative `images/…` path and change nothing else.
- Show a failed download as an alert under the page header.

## Must not

- Include annotations, replies, decision answers, or review status.
- Rewrite an `annotate-image:` reference that is not an image destination, such as one quoted in a code fence.
- Wait for approval, or move or replace Download report.

## Flow

Plan or document page → revision dropdown → More actions → Download Markdown → `.md`, or `.zip` when the revision has stored images.

## Verification

Submit a plan without images, open its page while the review is still pending, and choose Download Markdown. The saved `plan.md` equals the submitted text byte for byte. Add an image with `add_image`, submit a revision that shows it, and download again. `plan.zip` holds `plan.md` and `images/{imageId}-v1.png`, and the image in `plan.md` points at that file.
