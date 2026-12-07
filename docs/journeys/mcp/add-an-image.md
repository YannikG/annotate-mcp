---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/30
---

# Add an image

As an agent, I attach a picture to a plan or a document, and the same picture is not stored twice.

## Steps

1. Call `add_image` with the image bytes and the plan id or the document id.
2. Paste the returned `reference` into the next `annotate_plan` or `annotate_document`.
3. Call `add_image` again with the same bytes and use the same image.
4. Call `add_image` with `imageId` and `newVersion` true only when the picture itself changed, then paste the new reference.

Spec: [docs/specs/mcp/add-an-image.md](../../specs/mcp/add-an-image.md)
