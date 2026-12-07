# Design

Annotate keeps plans as immutable Markdown revisions and records a review against exactly one revision. `docs/vocabulary.md` defines the words used here.

## Module map

Annotate.Markdown is the shared project (`build/shared-projects.txt`). Annotate.Plans and Annotate.Reviews are features. Annotate.Web is the composition root: the only project that wires features together. Features may reference a shared project. Features do not reference each other.

| Project | References |
| --- | --- |
| Annotate.Markdown | none |
| Annotate.Plans | Annotate.Markdown |
| Annotate.Reviews | Annotate.Markdown |
| Annotate.Web | Annotate.Markdown, Annotate.Plans, Annotate.Reviews |
| Annotate.Markdown.Tests | Annotate.Markdown |
| Annotate.Plans.Tests | Annotate.Plans |
| Annotate.Reviews.Tests | Annotate.Reviews |
| Annotate.Web.Tests | Annotate.Web |
| Annotate.E2E.Tests | Annotate.Web |
| Annotate.Architecture.Tests | Annotate.Markdown, Annotate.Plans, Annotate.Reviews, Annotate.Web |

Inside a feature the code sits in three layers. Domain has no Entity Framework and no I/O. Application holds the public interface and records. Infrastructure is internal: the DbContext, mappings, and migrations. There is no repository interface. Tests call the public interface and use SQLite in memory.

## Source layout

Annotate.Markdown uses one namespace, `Annotate.Markdown`. Folders are for maintainers. The namespace does not follow the folders.

`Objects/` holds the public records. `Readers/` holds types that walk a span of source and return structure. `Scanners/` holds types that recognise one block kind. `PlanMarkdown` stays at the project root.

A later block scanner goes in `Scanners/`. A later reader goes in `Readers/`. A later public record goes in `Objects/`.

## Host

`dotnet run` binds to 127.0.0.1:24173, loopback only. MCP is at `/mcp`.

Pages are interactive server components and stay prerendered, so a plain GET returns the page's HTML; the review page hands its prerendered load to the interactive page in server memory under a token, so one page load reads the review once. A revision's Markdown is parsed once per string, and the plan text renders again only when its Markdown, block keys, annotations, decisions, or locks change, so typing a note does not redraw the plan.

The container process listens on 0.0.0.0:24173. Compose publishes 127.0.0.1:24173, and that connection arrives on the container network interface.

One SQLite file, `annotate.db`, lives in `Annotate:DataDir` when that setting is set, otherwise `$XDG_CONFIG_HOME/annotate`, otherwise `~/.config/annotate`. The file uses WAL. Migrations run at startup. Each feature owns its DbContext and its migrations history table. There are no cross-feature foreign keys. Reviews stores `revision_id` as a plain value.

## Tables

`projects(id, folder_path unique among projects that are not archived, display_name, created_at, archived_at nullable)`

Submitting a plan for a folder whose project is archived does not create a plan. The agent is told the project got archived and must ask the user what to do.

An archived plan leaves the active lists: pending, changes requested, recently approved, the dashboard pending list, and the project's active plan count. It stays on its page and appears under the project's Archived filter. Restoring it puts it back. Submitting a further revision of an archived plan inserts nothing. The agent is told the plan is archived, that archive is not a new variant, and that it must ask the user whether to restore the plan or start a new one. A submit with no previous revision still creates a new plan in an active project.

`plans(id, project_id, title, session_id, created_at, updated_at, archived_at nullable)`

`documents(id, project_id, title, session_id, created_at, updated_at, archived_at nullable, read_only_at nullable, folder_id nullable)`

`folders(id, project_id, parent_id nullable, name)` — the document library's folders. A null `parent_id` is a top folder; a null `folder_id` files a document at the top. Plans have no folder. A name is trimmed, 1 to 100 characters, has no `/`, and is unique among its siblings ignoring case. A folder never moves under itself or a folder inside it; `IFolders` refuses that, and refuses a folder from another project as a parent, a target, or a document's folder. Deleting a project cascades to its folders. Deleting a folder sets `folder_id` to null on any document still in it, and cascades to its child folders, so the catalog moves or deletes the contents first. Delete with contents collects the documents that are not archived in the folder and every folder under it, and removes them through the same staged path as deleting one document (`DocumentRemoval`): revisions, blocks, locks, and image rows in one save, then the image files whose hash no longer has a version. It returns their revision ids so the composition root removes their reviews. An archived document is never deleted by a folder delete: it moves with the contents, or goes to the top. `annotate_document` takes an optional `folder` path such as `Audits/2026`: on a document's first revision it matches names ignoring case, adds the missing folders in the same save as the document, and files the document in the last one. A later revision ignores it.

`block_locks(document_id, block_key)`

`images(id, plan_id nullable, document_id nullable, created_at)` — exactly one of `plan_id` and `document_id` is set. An image belongs to that plan or document.

`image_versions(image_id, number, content_hash, media_type, byte_length, created_at)` — immutable. `number` starts at 1. The bytes are a file `{DataDir}/images/{content_hash}`, one file per hash. The same bytes are not stored again. A later version is appended only when `add_image` is called with that image id and `newVersion` true. The page loads a version from `/images/{image_id}/{number}`, which returns its media type and `Cache-Control: public, max-age=31536000, immutable`, because a version never changes.

`revisions(id, plan_id nullable, document_id nullable, number, parent_revision_id, markdown, summary, story_url, acceptance_criteria, agent nullable, model nullable, client_name nullable, client_version nullable, created_at)` — immutable. Exactly one of `plan_id` and `document_id` is set. `agent` and `model` are required on `annotate_plan` and `annotate_document`. A submit that omits either is refused and inserts nothing. A later revision does not inherit them from its parent. `client_name` and `client_version` come from the MCP client and may be null. Each value is at most 100 characters.

`blocks(revision_id, ordinal, block_key, kind, section_path, source_start, source_end, content_hash)`

`reviews(id, revision_id unique, status pending|approved|changes_requested, decided_at, feedback, created_at)`

`annotations(review_id, ordinal, kind, block_ordinal, start_offset, end_offset, text, replacement, comment, created_at, block_key nullable, author operator|agent, accepted nullable)`

`annotation_replies(review_id, annotation_id, ordinal, reply_id, text, created_at)` — one level under an annotation. Deleting the annotation deletes its replies.

`decision_answers(review_id, fence_id, answer, is_other)`

`preferences.json` in the same directory as `annotate.db`, storing `autoCloseOnSubmit`.

A block key is reused when the content hash and section path are the same. Otherwise, the same section path and the same position within that section reuse the key and mark the block changed. Otherwise the block gets a new key. Revision 1 is all new keys.

## Public surfaces

`PlanMarkdown.Parse` and `PlanMarkdown.Guide`.

`IPlans`: `SubmitAsync`, `ProjectsAsync`, `ArchivedProjectsAsync`, `ProjectAsync`, `RenameProjectAsync`, `ArchiveProjectAsync`, `RestoreProjectAsync`, `DeleteProjectAsync`, `PlansAsync`, `ArchivedPlansAsync`, `ArchivePlanAsync`, `RestorePlanAsync`, `DeletePlanAsync`, `PlanAsync`, `RevisionAsync`, `RevisionActivityAsync`, `DiffAsync`.

`IImages`: `AddAsync`, `ReadAsync`, `ReferencedAsync`, `SweepAsync`. `add_image` is the MCP tool. It stores png, jpeg, gif, or webp, at most 8 MiB, on one plan or one document. Identical bytes return the existing image. Different bytes append a version only when the caller sets `newVersion`. Archive keeps the files. Deleting the plan, the document, or the project deletes a file whose hash no longer has a version. A submit that names an unknown `annotate-image:{id}/{version}` inserts nothing.

`IFolders`: `FoldersAsync`, `CreateAsync`, `RenameAsync`, `MoveAsync`, `MoveDocumentAsync`, `DeleteAsync`. `DeleteAsync` takes `OnlyIfEmpty`, which returns `NotEmpty` and changes nothing while the folder holds a child folder or a document that is not archived, `DeleteContents`, or `MoveContents(target)`.

`IDocuments`: `SubmitAsync`, `DocumentsAsync`, `ArchivedDocumentsAsync`, `ArchiveAsync`, `RestoreAsync`, `DeleteAsync`, `SetReadOnlyAsync`, `SetBlockLockAsync`, `DocumentAsync`, `RevisionAsync`.

`IReviews`: `OpenAsync`, `FindAsync`, `ForRevisionAsync`, `PendingAsync`, `ListAsync`, `WaitAsync`, `ApproveAsync`, `RequestChangesAsync`, `SaveAnnotationsAsync`, `AddBlockCommentAsync`, `AddReplyAsync`, `DeleteAnnotationAsync`, `DeleteReplyAsync`, `SetAcceptedAsync`, `SaveAnswerAsync`, `RemoveRevisionsAsync`.

`annotate_block` takes a review id, a block id, and a comment. The review must be pending and the block id must be a stored block key on that review's revision. Otherwise it returns an error and writes nothing. The note is a comment on that whole block, from an agent, and it starts not accepted. A person does not comment on a block. `AddBlockCommentAsync` refuses any other author with `A block comment comes from an agent.` A missing review returns `Error: Review was not found.` A block id that is not on that revision returns `Error: Block was not found.` A blank comment returns `Error: Comment was rejected.` A decided review returns `Error: Review already decided.`

`list_revision_blocks` lists the stored blocks of one revision, separated by a blank line. Each entry is `blockId` (the stable block key), `kind`, and the first line of that block's markdown, trimmed. A document revision also includes `locked: true` or `locked: false`. `read_revision_block` takes a revision id and a block id and returns that block's markdown. A missing revision returns `Error: Revision was not found.` A review id is not a revision id, so passing one returns that same error. A block id that is not on that revision returns `Error: Block was not found.` A locked block, or a read-only document, refuses `annotate_block` and writes nothing.

## Routes

`/`, `/projects`, `/projects/{id}`, `/projects/{id}/documents`, `/projects/{id}/documents?folder={folderId}`, `/plans/{id}`, `/plans/{id}/revisions/{revisionId}`, `/documents/{id}`, `/documents/{id}/revisions/{revisionId}`, `/revisions/{id}`, `/review/{id}`.

The plan page opens on the newest revision at `/plans/{id}`. Choosing an older revision moves the address to `/plans/{id}/revisions/{revisionId}` and shows that revision. Choosing the newest revision returns to `/plans/{id}`. Refreshing either address shows the revision it names. The document page does the same at `/documents/{id}` and `/documents/{id}/revisions/{revisionId}`.

A document is its own row in the same project. Its revisions use the same `revisions` and `blocks` tables, with `document_id` set and `plan_id` null. `block_locks` stores the heading key. That lock keeps the heading and the following blocks by order, until the next heading; repeated heading text therefore starts a separate lockable section. A lock absent from the parent revision does not constrain a branch from that parent. A later revision that changes or drops covered text is refused and writes nothing. `read_only_at` freezes annotations, request changes, and new revisions, including work attempted from an already open review. The document page is the view. Its page header has the same revision dropdown as a plan. The title and the project's document list show document states only: Review open while any revision of the document has a pending review, Read-only, and Archived. A document has no approval, so a revision's review status appears only in the revision dropdown, where an approved review reads Accepted. `annotate_document` takes an optional `title`. The title names the topic and stays stable across revisions: a revision without `title` keeps the document's title, and the first revision without one takes the summary or the first heading. A `title` that names a revision, such as `Rev. 3`, `Revision 2`, `v3`, or `Version 2`, is refused and inserts nothing. Its header's overflow menu downloads the selected revision as Markdown, sets read-only (Make read-only, or Make editable to lift it), archives, restores, and deletes after confirmation. Lock and unlock sit at the end of a heading in the document review. Hover or keyboard focus reveals the control on a fine pointer; touch keeps it visible. A locked heading keeps an orange lock visible, shows a Locked chip, and shares a light tint with the blocks it covers; the text keeps full contrast. Selecting that locked text, or using an annotation shortcut on it, shows a toast and does not open the annotation popup. Lock changes refresh coverage immediately. The document page header downloads the selected revision as standalone HTML. The review page for a document has Request changes and Accept, and no Approve or Auto-close. Accept stores the review as approved, saves no annotations, and opens the document page; it is unavailable under the same rule as Approve and refused while the document is read-only. `await_document_review` then returns `accepted`, and a later `annotate_document` with that `previousReviewId` adds the next revision. Its diff shortcut compares the selected revision with its document parent. Exit review mode sits on the right of the review page header, in the same place as Continue review on the document page, and opens the document. On a plan review it opens the plan. Project browse shows Plans and Documents as one row of links under the project header, at `/projects/{id}` and `/projects/{id}/documents`, each with its count of items that are not archived. That row is the page's only navigation. Under it, one line holds status filter chips on the left and a title filter on the right. Document chips are All (every document that is not archived), Review open, Read-only, and Archived; each asks SQLite for one page of 20 documents. The title filter narrows the current list in SQLite: a case-insensitive substring of the title, applied to the rows and the chip counts. Choosing a chip or typing a filter starts again at page 1. That row is absent on a plan, document, revision, or review page. Dashboard counts stay plan-only.

The project's Documents view is one place: the child folders of the folder on screen, by name, then its documents. The folder on screen is the `folder` query value, so back, forward, refresh, and links keep it; an unknown folder, or one from another project, is Not found. Inside a folder, a trail in the list area (`Documents / Audits / 2026`) links each step but the last; it is location, not a second navigation level. All, Review open, and Read-only count and list the documents filed directly in that folder, and the title filter narrows those documents and the child folders by name, without searching inside child folders. Child folders show under All on the first page. Archived lists and counts the whole project without folders, so an archived document leaves its folder's view and returns when restored. The count beside the Documents tab stays project-wide.

The home page is a dashboard. Its headline metrics and 12-week outcome graph count active projects only. Headline metrics are approval rate, first-pass approval, median time to decision over the last 30 days, median annotations on change requests, and plans plus revisions created in the last 30 days. A full-width list above those metrics shows every plan in an active project whose newest revision is still pending and whose plan is not archived, oldest first, and each card opens that plan's page. The project table lists every project, archived last. Its Pending column counts the project's plans whose newest revision is pending and that are not archived, the same rule as the pending list, so a plan counts once and Pending never exceeds Plans. Agent and model tables, and the list of plans whose revisions changed agent or model, also count active projects only. Revisions written before attribution existed are grouped as Unknown. Project pages filter their own plans with status chips: All (every plan that is not archived, newest update first), Review open, Changes requested, Approved, and Archived. Each chip asks SQLite for one page of 20 plans and for every chip's count. The page size is fixed. Review open, Changes requested, and Approved list a plan once, by the newest revision's review. An older review stays on its revision and review pages. Archived plans are omitted from the other chips and listed under Archived. The plan page header's overflow menu downloads the selected revision as Markdown, and archives, restores, and deletes that plan; those actions are not repeated on the list. `archive_plan` is the MCP tool for the same archive. It tells the agent that the tool only archives a finished plan and is not how a new variant is submitted. A new variant remains `annotate_plan` with `previousReviewId`. The approved wait result repeats the plan id. The project directory has its own page. Project plan lists share one item component for title, revision, updated date, and the newest revision's review status as a badge (Review open, Changes requested, or Approved), plus Archived under the Archived chip. The entire card opens the plan page, while the project link stays independently clickable. The dashboard pending card opens the plan page too, where Continue review leads on. Titles do not change on hover. A copy icon may appear at the start of a heading. A plan whose newest revision has no review appears only under All, without a status badge. Empty lists and side panels share one empty-state component. Plan, revision, and review pages share a breadcrumb whose first link is Projects and whose project name links to that project. On a document page the breadcrumb goes on with Documents and the document's folders, top first, each linking to that folder's view.

JavaScript is selection.js, diagrams.js, the report script, theme.js, clipboard.js, diagram-viewer.js, image-viewer.js, and a local Mermaid bundle. diagrams.js renders mermaid fences on the page. At download it draws each fence in the light theme and writes that SVG into the report. theme.js applies the saved theme from localStorage before first paint and persists the toggle; it is an external file because the content security policy forbids inline scripts. A mermaid fence renders as a diagram. Enlarge on that diagram opens the same SVG in a viewer that nearly fills the viewport. It opens fitted and centered. Zoom in, zoom out, and the wheel change the scale around the pointer or the middle; dragging moves it; Recenter fits and centers it again. Close, Escape, or the backdrop puts it back in the column. The control sits outside the fence source, which stays annotatable. A theme change redraws the diagram in place, including while it is enlarged. A downloaded HTML report stores each mermaid fence as that SVG, including Enlarge, and inlines the viewer without the Mermaid bundle so the file works on its own. Any other fence in that file stays source. A stored image is centered on the plan, document, revision, and review pages. Enlarge opens it in its own viewer: fitted and centered, zoom, wheel, drag, and Recenter. The report inlines those bytes and does not include Enlarge or the image viewer.

Inline code shows without its backticks on the page, in the contents nav, and in the downloaded report. On the page the backticks stay in the DOM, visually hidden, so a selection inside the code still maps to Markdown source offsets. Ordinary code fences show their body with a language label, without fence markers. Indentation from the opening fence is removed while each displayed line keeps its original source offsets. Downloaded HTML reports use the same body and language.

Diff and patch fences render as a unified diff with old and new line numbers, markers, and colored rows. Each line's text keeps its Markdown source offsets for annotations. The plan, review, and revision pages use the same block renderer. Wide tables scroll horizontally within the plan instead of squeezing their columns or widening the page.

Decision fences appear in the plan as question cards with their options. Pending reviews provide an Answer button on the card that opens the existing decision dialog; saved answers also appear on the card. Plan and revision pages show the question without editing controls. Questions and option text keep their source offsets for annotations.

The shared navigation stays visible on every route, including while a review loads. It contains navigation links and the theme switch and stays on one row on small screens.

Plan, document, revision, and review pages share one page header: the breadcrumb, the title with its state badges, a meta line with the revision number, agent, model, and date, and the page commands on the right. On a plan, document, or revision page those commands are the panel toggles, the copy menu, the revision dropdown, Download report, the primary action, and a More actions menu for secondary and destructive actions. On the review page they are the panel toggles, the copy menu, Exit review mode, and the review actions. No page has a separate toolbar. State badges run inline after the title text. Annotation commands live in exactly one place: the selection popup that stays beside the quote. The keyboard shortcuts d, r, s, and c trigger the same popup commands. Submission actions remain distinct from annotation commands.

Below 1100px, Contents, Decisions, and Annotations buttons open side-panel flyouts that start closed. Contents opens from the left; the other panels open from the right. Close, Escape, and clicking outside dismiss the flyout. Selecting a contents link or a decision closes its panel. Review submission controls move into an Actions disclosure, while annotation commands remain available in the selection popup. At 1100px and above the panel buttons disappear and the page uses three columns: Contents, the document, and Annotations or the review panels. While the right column would hold only an empty Annotations panel, it collapses and the document takes its width; the Annotations button shows while it is collapsed and opens it, and the first annotation opens it too. The layout fills the available page width, with side columns that grow with the viewport to give their contents room.

Editor controls use labelled groups, native buttons, a custom revision dropdown, visible keyboard focus, and normal Tab navigation. Panel buttons expose their open state with `aria-expanded`. The groups do not use the ARIA toolbar role: the [WAI-ARIA toolbar pattern](https://www.w3.org/WAI/ARIA/apg/patterns/toolbar/) requires its own arrow-key navigation, whereas these controls retain native keyboard behavior. Responsive menus keep the same commands and callbacks as their desktop counterparts.

A plan with a pending review shows a Continue review action in its header that leads to the review page, so a pending plan is never a dead end. A plan whose selected revision is approved shows a Download report action in the header that saves the standalone HTML report; a download failure surfaces as an alert. A document page shows the same action for the selected revision, labelled as a document report, without waiting for approval. Download Markdown, in the More actions menu of both pages, saves the selected revision whatever its review status: `plan.md` or `document.md` holds the stored Markdown byte for byte, UTF-8 without a BOM. When the revision shows stored images, it saves `plan.zip` or `document.zip` instead (System.IO.Compression), holding that Markdown and `images/{imageId}-v{n}.{ext}` read through `IImages`, with each `annotate-image:` image destination rewritten to that relative path inside its own source span. Annotations are not included. The report script saves both files from base64 bytes and a content type; the HTML report path is unchanged. Plan, revision, and review pages show the story link and acceptance criteria above the document. Who wrote the revision is in the header's meta line, not a separate block. Their right panel lists saved annotations using the same cards as reviews. Side panels use distinct neutral card surfaces, rounded corners, and soft shadows. Headers and empty states have no inset background; annotation cards separate the kind badge, quote, and suggested text. Revision block changes sit below the document in a panel that starts collapsed.

Review annotations also appear in the plan text: deletion and replacement strike out the original, replacement and insertion show the suggested text, and comments highlight their quote. While a note dialog is open, its quote stays marked in the text as the annotation it will become, so the selection is never lost; the mark appears only in the document, not in the annotations panel, until the note is saved. Drafts update in the review as they are added or undone, and those changes are saved in SQLite at once. Typed note text is saved after a short pause, and also when the note is saved or the review is left. They survive navigation and reloads while the review stays pending, without feedback or a decision notification. Requesting changes submits the saved annotations once. Unaccepted agent notes and their replies are dropped, and the confirm dialog asks first when any would be dropped. Approve, and Accept on a document, stay unavailable while any annotation remains. An accepted agent note still blocks approval. Undo removes their marks and saved draft records. A save failure retains the local edit and offers a retry. Saved annotations appear on the review, plan, and revision pages. Proposed text has no source offsets and is excluded from selections; the original text keeps its Markdown offsets.

Downloaded HTML reports embed their own CSS for typography, context, code, tables, responsive layout, and printing. They do not depend on the running app or an external stylesheet.

Later direction, not built: agent tools that replace a block or section by key, and that restore a block from an older revision. The stored shape allows that without a schema change.

## Visual tokens

`docs/ui.md` is the design language: principles, tokens, components, and the rules in `sg-rules/`. Every visual decision lives as a token in `wwwroot/css/tokens.css`, with a light value on `:root` and a dark value on `.dark`. Stylesheets reference tokens; they never carry colour literals, raw z-index values, or `!important`.

Font: system-ui, "Segoe UI", sans-serif. Paper `#f6f8fa` / `#0d1117`. Ink `#1f2328` / `#f0f6fc`. Accent `#0969da` / `#1f6feb`. The navigation band is dark neutral in both themes. Approve `#1a7f37` / `#238636` with white text.

The mark is the word Annotate in text. There is no logo image.
