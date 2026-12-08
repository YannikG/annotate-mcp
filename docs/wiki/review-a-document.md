# Review a document

A document is for writing that stays open across many rounds: an audit, a report, an analysis. The agent sends it with `annotate_document`. You review each revision with the same tools as a [plan](review-a-plan.md), but a document is never approved. You accept a revision, and the document stays open for the next one.

The title stays the same across revisions unless the agent sends a new one.

## Accept or request changes

The review page has Accept next to Request changes.

- **Accept** closes the review without feedback and opens the document page. The agent gets `accepted`. Accept is available only when no annotation, draft, or decision block is left. The revision dropdown shows that revision as Accepted, and the agent can send the next revision when you ask for it.
- **Request changes** sends your annotations and answers. The agent gets `changes_requested` and revises.

## Lock a section

![A document review with the Summary section locked](../images/document-locked.webp)

Lock the parts you agree with, so later revisions keep them. In the review, hover a heading and click the lock icon at the right. The heading and the text under it, up to the next heading, are locked. The section is tinted and the heading shows a Locked chip. Click the icon again to unlock.

While a section is locked:

- A revision that changes or removes it is refused with "A locked block was changed."
- Selecting its text shows "This block is locked." instead of the popup.
- An agent cannot comment on it with `annotate_block`.

## Make it read-only

More actions → Make read-only freezes the document, including a review that is open in another tab. The agent gets `read_only`, and further revisions are refused with "Document is read-only." Make editable lifts it.

## States

The title and the document list show the document's state: Review open, Read-only, or Archived. The status of each revision's review shows in the revision dropdown.

More actions on the document page, in order: Download report, Download Markdown ([export](export.md)), Make read-only or Make editable, Move, Archive or Restore, and Delete. Archive, Restore, and Delete ask first. A document's card in the list has its own More actions menu with Move, Archive or Restore, and Delete. Delete also removes pictures that no other plan or document uses.

## Folders

![The Documents tab with two folders and three documents](../images/documents.webp)

Documents can sit in folders; plans cannot. On a project's Documents tab:

- New folder, next to the search field, adds a folder where you are.
- A folder card opens the folder. Its More actions menu renames, moves, or deletes it.
- Inside a folder, a trail above the list (Documents / Audits / 2026) shows where you are. Each step takes you back up. The address names the folder, so a shared link opens the same place.
- To file a document, choose More actions → Move on its card, or open it and choose More actions → Move. Its breadcrumb then shows its folders.
- With a mouse, drag a document or folder card onto a folder card to move it there, or onto a step of the trail to move it up.

The status chips, the counts, and Filter by title apply to the folder on screen; the filter does not look inside child folders. Archived lists every archived document in the project, without folders. A restored document goes back to its folder.

Deleting an empty folder happens at once. A folder with contents asks whether to move them somewhere else or delete them too. Folder names cannot be empty, longer than 100 characters, contain `/`, or repeat a sibling's name.

An agent can file a new document with a `folder` path such as `Audits/2026`. Missing folders are created. Later revisions leave the document where you put it.
