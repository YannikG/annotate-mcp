---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/30
---

# Spec: Enlarge an image

## Must

- Show a stored image centered on the plan, document, revision, and review pages.
- Show Enlarge outside the annotatable source.
- Open that image in one viewer that nearly fills the viewport.
- Open fitted and centered. Zoom in and zoom out, from the buttons, from `+` and `−`, and from the wheel. Drag to pan. Recenter, and `0`, fit and center it again.
- Close with Close, Escape, or the backdrop, and put the image back in the column.
- Draw each stored image in a downloaded plan or document report, centered, from the bytes stored for that version.
- Leave a report that has no mermaid fence free of script. A report that has a mermaid fence keeps the diagram viewer and does not add the image viewer.

## Must not

- Open the image in the Mermaid viewer or in the form dialog.
- Put Enlarge, zoom, or the image viewer in the downloaded HTML.
- Fetch a remote `https` image or give it Enlarge.

## Flow

Stored image → Enlarge → zoom or pan → Recenter or close → image is inline again. Download shows the picture without Enlarge.

## Verification

Open a plan whose revision contains a stored image. Confirm it is centered. Enlarge it, zoom in, drag, Recenter, close with Escape, and confirm it is back in the column. Download the report, open the file with Annotate stopped, and confirm the picture is visible and Enlarge is absent.
