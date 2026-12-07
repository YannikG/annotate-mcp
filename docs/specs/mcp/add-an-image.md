---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/30
---

# Spec: Add an image

## Must

- Accept `add_image` for one plan or one document, and return `image_id`, `version`, `reference`, and `created`.
- Store png, jpeg, gif, and webp when the bytes match the type. Refuse anything else, including SVG, and refuse a decoded body over 8 MiB.
- Return the existing image when the bytes are already stored on that plan or document, and write no second file.
- Append the next version only when `imageId` is set, `newVersion` is true, and the bytes differ. Leave earlier versions readable.
- Refuse different bytes for an existing image when `newVersion` is not true, and write nothing.
- Refuse `add_image` when the plan or document is missing, archived, or the document is read-only.
- Refuse `annotate_plan` or `annotate_document` that names an unknown `annotate-image:{id}/{version}`, and insert nothing.
- Keep the files when the plan or document is archived.
- Delete a file when the plan, document, or project is deleted and no remaining version cites that hash.

## Must not

- Store the bytes in the revision Markdown or in SQLite.
- Append a version for identical bytes.
- Rewrite an older revision when a version is appended.
- Treat a file path or a base64 blob in the Markdown as a stored image.

## Flow

`add_image` → paste `reference` into the next revision → the page and the report show that version.

## Verification

Call `add_image` twice with the same PNG and confirm one file and `created=false` on the second call. Call it with different bytes and no `newVersion` and confirm a refusal. Call it with `newVersion` true and confirm version 2, with version 1 unchanged. Submit a missing version and confirm no revision is inserted. Delete the plan and confirm the file remains while another document cites the hash, then goes away with that document.
