# Images and diagrams

A plan or a document can show stored pictures and Mermaid diagrams. Both can be enlarged.

## Stored images

The agent stores a picture with `add_image` on one plan or one document and gets back a reference such as `annotate-image:{id}/1`. It puts that reference in the next revision as Markdown: `![Product card](annotate-image:{id}/1)`.

- PNG, JPEG, GIF, and WebP up to 8 MiB are accepted. SVG is not.
- The same bytes return the existing image, so nothing is stored twice.
- A changed picture becomes version 2 only when the agent asks for a new version. Earlier revisions keep showing the version they named.
- An image from another website gets no Enlarge, and the page's content security policy keeps the browser from loading it. Store the picture instead.

The picture is centered in the text. Enlarge opens it in a viewer:

![A stored image open in the viewer](../images/image-viewer.webp)

- Zoom in and Zoom out, the `+` and `−` keys, or the mouse wheel.
- Drag to move around.
- Recenter, or `0`, fits it again.
- Close, Escape, or a click outside closes the viewer.

Archive keeps the pictures. Deleting a plan or a document removes its pictures unless another plan or document still uses them.

## Mermaid diagrams

A code block with the language `mermaid` is drawn as a diagram. Enlarge opens it in the same viewer as a picture, and it follows the light or dark theme. The fold under the diagram shows its Mermaid source.

## Captions

A `Figure:` line under a picture or a diagram numbers it as Fig. 1, Fig. 2. See [references, figures, and tables](references-figures-and-tables.md).

## In a download

The [HTML report](export.md) draws each diagram and keeps its Enlarge viewer. Stored pictures are in the report too, centered, without a viewer. The Markdown download is a `.zip` with an `images/` folder when the revision shows stored pictures.
