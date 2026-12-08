---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/37
---

# Spec: Organise documents in folders

## Must

- Keep folders in the project's document library only. A folder holds documents and child folders. Plans never sit in a folder.
- Show one place in the project's Documents view: the child folders of the folder on screen first, by name, then its documents. A folder card opens that folder.
- Name the folder on screen in the address, as `/projects/{id}/documents?folder={folderId}`, so back, forward, refresh, and a shared link open the same folder. A folder id that is unknown or from another project shows Not found.
- Show a trail inside the list area while a folder is open, such as `Documents / Audits / 2026`. Every step but the last is a link. It is location, not a second navigation level.
- Show the document's place in the document page breadcrumb: Projects / project / Documents / each folder, top first. Every folder step links to that folder's view.
- Apply the status chips and the title filter to the folder on screen only. All, Review open, and Read-only count and list the documents filed directly in that folder. The title filter narrows those documents by title and the child folders by name. It does not search inside child folders.
- Show child folders under All, on the first page. Review open and Read-only list documents only.
- Show archived documents under the Archived chip, from the whole project, without folders, trail, or New folder. An archived document keeps its folder and returns to it when restored.
- Keep the count beside the Documents tab for the whole project.
- Create a folder in the folder on screen with New folder, a secondary button in the controls line. Rename, move, and delete a folder from the More actions menu on its card. Move a document from the More actions menu in the document page header or on its card in the list.
- Offer Move, Archive or Restore, and Delete on each document card's More actions menu, with the same confirmations as the document page. The move picker opens on the folder the document sits in.
- Move a document or folder card by dragging it onto a folder card, or onto a step of the trail that is not the folder on screen. Mark the target while a card is over it. A refused drop says why under the list. Keep the Move menus for keyboard and touch.
- Refuse an empty folder name, a name longer than 100 characters, a name with `/`, and a name already used by a sibling folder, ignoring case.
- Keep one folder when two requests add the same sibling name at once; the later one files into the folder the first added.
- Delete a folder with its contents, or a document, completely or not at all.
- Refuse to move a folder under itself or under a folder inside it, in the catalog, not only in the picker.
- Refuse a target folder from another project, for folders and documents alike.
- Delete an empty folder without asking. A folder whose only documents are archived counts as empty; those documents go to the top of the library.
- Ask before deleting a folder that holds a child folder or a document that is not archived. The dialog either moves the child folders and documents to a chosen folder or the top, or deletes them with everything inside them. Either way the folder is gone.
- Delete documents through the same path as Delete on the document page, so their revisions, reviews, locks, and pictures go too.
- Remove a project's folders when the project is deleted.
- Accept an optional `folder` path on the first `annotate_document` of a document, such as `Audits/2026`, create the folders that are missing, and file the document there.

## Must not

- Put a plan in a folder.
- Show a second tab row or a separate folder tree beside the list.
- Delete an archived document because its folder was deleted.
- Move a document because a later revision named another `folder`.
- Move a folder's contents into the folder being deleted or a folder inside it.
- Move a folder dropped on its own card, or follow a dropped card's link.

## Flow

Documents → New folder → name it → folder card → open the folder → document page → More actions → Move → choose the folder → back in the folder, the document is listed → trail step opens the parent folder.

Delete on a folder card → empty: gone → not empty: dialog → move contents or delete contents → gone.

## Verification

Create Audits and Audits/2026, move a document into 2026 from its page, open 2026 from the document page breadcrumb, open 2026 from its card and see the document, then open Audits from the trail and use back to return. Try to move Audits under 2026 and see it refused. Delete an empty folder and see no dialog. Delete a folder with a document and choose delete contents: the document and its reviews are gone. Archive a document in a folder and find it under Archived. Move and archive a document from its card in the list. Drag a document onto a folder card, then from inside that folder onto the Documents step of the trail. `tests/Annotate.Plans.Tests/FolderTests.cs`, `tests/Annotate.Web.Tests/ProjectDocumentFolderTests.cs`, and `tests/Annotate.E2E.Tests/DocumentFolderTests.cs` cover these.
