# UI

The design language for Annotate. Read this before touching `Components/` or `wwwroot/css/`. The rules in `sg-rules/` and `build/source-limits.sh` enforce the hard rules; the rest is convention.

## Principles

**One action, one place.** Each action exists in exactly one control. Annotating happens only in the selection popup. Review submission happens only in the review actions (desktop panel or Actions flyout). If an action seems missing somewhere, that is the design, not a gap. The one exception: a document card in the Documents list repeats Move, Archive or Restore, and Delete from the document page, so a library can be tidied without opening each document. Dragging a document or folder card onto a folder card or a step of the folder trail moves it too; the Move menus stay the keyboard and touch path.

**Tokens, not literals.** Colours, shadows, z-index, spacing, radii, and type sizes come from `tokens.css`. A stylesheet that needs a value the tokens do not have gets a new token, not a literal.

**Components, not markup.** Buttons, badges, dialogs, context blocks, and empty states come from `Components/Ui/`. A view never writes `<button class=...>` or a hand-rolled overlay.

**`data-*` is the contract.** `data-*` attributes are the test and JavaScript hooks. Never rename or remove one without updating its consumers. Styling hooks are classes; behaviour hooks are `data-*`.

**Light and dark are one design.** Every token has a light value on `:root` and a dark value on `.dark`. A feature is not done until both themes render it correctly. The choice persists: `theme.js` applies the saved theme to `<html>` before first paint and stores the toggle in localStorage. Never introduce an inline script for this — the CSP forbids them.

## Hard rules (enforced by sg-rules and build/source-limits.sh)

- Colour literals (`#hex`, `rgb()`, `hsl()`) exist only in `tokens.css`.
- `z-index` outside `tokens.css` is always `var(--z-*)`.
- `!important` is forbidden everywhere.
- Bare element selectors (`button`, `input`, `a`, `textarea`, `kbd`) exist only in `base.css`. Everything else styles classes or `data-*` attributes. There is no native `<select>` anywhere; dropdowns are `<Select>` (`no-native-select`).
- The `btn` class appears in `.razor` files only inside `Components/Ui/`, wherever it sits in the class list. Every other view uses `<Button>`, with `Href` when it navigates (`sg-rules/no-hand-written-button.yml`; `sgconfig.yml` parses `.razor` as HTML for it).
- No `.razor` file has an inline `style` attribute (`no-inline-style`).
- Components never call `PlanMarkdown.Parse`; they read `ParsedPlans.Of`, which parses each revision string once (`no-plan-parse-in-razor`, `no-plan-parse-in-components`).
- Every `.css` file stays at or under 500 physical lines.

## Stylesheet map

Stylesheets load in this order from `App.razor`. Each has one job.

| File | Job |
| --- | --- |
| `tokens.css` | Every design decision: colours (light + dark), shadows, z-index, type, space, radius |
| `base.css` | Reset and the only bare-element styles; `.visually-hidden`, `.mono`, the Blazor error boundary |
| `ui.css` | The component library: buttons, badges, filter chips, stacks, empty states, notices, alerts, context blocks, breadcrumbs, the select dropdown |
| `cards.css` | Plan, project, and folder cards, and the tools beside the title filter |
| `dashboard.css` | Dashboard metrics, the weekly chart, and the summary tables |
| `dialogs.css` | Dialog shell, backdrops, choices, split buttons, the overflow menu |
| `layout.css` | Shell, navigation, footer, page frames, the page header, the project tab row, grids, responsive breakpoints |
| `panels.css` | Side panels, contents nav, flyouts, the 1100px desktop rules |
| `document.css` | Rendered plan prose: headings, code blocks, mermaid, diff blocks, decision cards, locked sections and the Locked chip |
| `references.css` | Citation and cross-reference links, figure and table captions, and the References list |
| `review.css` | Annotation marks in text, annotation cards, the selection popup, the diff list |
| `diff.css` | The changes page: the section tree and the side-by-side diff of one section |
| `copy.css` | Desktop hover controls that copy a plan id, a review id, or a heading's review id and block key, and the toast |

Scoped `.razor.css` files remain for Blazor infrastructure only (`MainLayout`, `ReconnectModal`). They follow the same rules.

## Tokens

**Surfaces.** `--paper` (page), `--surface` (raised), `--surface-sunken` (recessed), `--sheet` (cards and dialogs), `--panel-surface` / `--panel-line` / `--panel-inset` (side panels). Ink is `--ink`; secondary text is `--muted`; borders are `--line`.

**Accent and status.** `--accent`, `--accent-ink`, `--accent-soft`, `--on-accent`. Status triples follow the same shape: `--danger*`, `--success*`. Approval is its own pair: `--approve`, `--on-approve`. Focus rings use `--focus`.

**Navigation band.** The top navigation is dark neutral in both themes and uses its own `--nav-*` token set so contrast never depends on the page theme.

**Annotation marks.** `--mark-*` for comment highlights, deletions, and insertions in the plan text.

**Locks.** `--lock` and `--lock-ink` for the lock control and the Locked chip; `--lock-soft` tints a locked section.

**Diff editor.** `--editor-*` for rendered diff fences and the changes page. `--editor-add-word` and `--editor-del-word` mark the changed words inside a modified line.

**Overlays.** `--backdrop` for modal dialogs, `--panel-backdrop` for flyout click-catchers.

**Shadows.** `--shadow-sm`, `--shadow-md`, `--shadow-panel`, `--shadow-flyout`, `--shadow-lg`. Pick the smallest that separates the element from what is beneath it. Flyout shadows are directional so they fall across the page: left-anchored flyouts use the mirrored `--shadow-flyout-left`.

**Type.** `--font-sans`, `--font-mono`. Sizes `--text-xs` through `--text-2xl`. Weights `--weight-medium`, `--weight-semibold`, `--weight-bold`. Body text is `--text-base`; secondary text is `--text-sm`; labels and badges are `--text-xs`.

**Space.** `--space-1` (0.25rem) through `--space-7` (3rem). No other spacing values.

**Radius.** `--radius-xs` (4px) for small inline elements, `--radius-sm` (6px), `--radius-md` (8px) for buttons and inputs, `--radius-lg` (12px) for cards and dialogs, `--radius-pill` for badges.

**Layers.** `--z-raised` 1, `--z-backdrop` 20, `--z-flyout` 30, `--z-modal` 40, `--z-popover` 50 (selection popup), `--z-system` 100 (reconnect UI). Nothing escapes this scale.

## Components

All live in `src/Annotate.Web/Components/Ui/` and are in scope via `_Imports.razor`.

**`<Button>`** — the only button, and the only button-styled link. `Variant` is `Secondary` (default), `Primary`, `Quiet`, or `Destructive`. `Type` defaults to `button`; pass `Type="submit"` inside forms. `Href` renders an `<a>` with the same classes, for navigation such as Continue review or Exit review mode. Extra attributes (including `data-*` and `class`) splat onto the element. Icon-only buttons set `Icon="true"` and keep an `aria-label`. Buttons inside an annotation card set `Small="true"`.

**`<FilterChips>`** — one status filter over a list. `Items` are `FilterChip(Key, Label, Count)`; each chip carries `data-filter={Key}` and `aria-pressed`, exactly one is pressed, and choosing another raises `SelectedChanged` with its key. The count shares the label's size and baseline with tabular figures; a zero count stays visible but muted.

**`<OverflowMenu>`** — the "More actions" icon button for a page's secondary and destructive actions. `Items` are `MenuItem(Key, Label, Destructive)`; each item carries the hook `data-{Key}`, and choosing one raises `Selected` with its key. A destructive item sits last, under a divider. The items stay in the DOM with `hidden` while closed. Focus stays on the trigger, as in `<Select>`: Enter, Space, or Arrow Down opens; the arrows, Home, and End move the active item (`aria-activedescendant`); Enter or Space chooses it; Escape, Tab, or the backdrop closes.

**`<Badge>`** — a status pill. `Tone` becomes `data-state`: `pending`, `approved`, `changes`, or `neutral`. Styling keys off `data-state`, so the badge never carries a per-view class.

**`<Select>`** — the only dropdown. A labelled trigger button shows the current value and a chevron; `ValueText` replaces that value with shorter text (the full label stays in the trigger's `title` and in the options), and `LabelHidden` keeps the label only for screen readers, so the trigger and list stay named by it; the custom listbox (`role="listbox"`, options as `role="option"`) drops below it, so the open state follows the design system too. Arrows move the selection while open, Enter/Space toggles, Escape or the backdrop closes. While the list is open its key events stop at the trigger, so Escape inside a `<Dialog>` closes only the list; a second Escape closes the dialog. Never use a native `<select>` — its option popup cannot be styled. Extra attributes (including `data-*`) splat onto the wrapper.

**`<Dialog>`** — the only modal shell for Blazor views. Renders the overlay, backdrop button, and `role="dialog"` panel with `aria-modal` and `aria-labelledby`. Escape and backdrop click raise `Close`. `LabelledBy` must point at the id of the dialog's heading. Form dialogs stay `min(32rem, …)` wide. The Mermaid viewer is built in `diagram-viewer.js` from these same classes, because the rendered SVG is inserted by script and a Blazor re-render would drop it. That panel is nearly the viewport. Zoom in, Zoom out, and Recenter live only there, and dragging the diagram pans it.

**`<ConfirmDialog>`** — a `Dialog` with title, body, optional `Error` alert, and Cancel/Confirm actions. `ConfirmVariant` defaults to `Primary`; use `Destructive` for irreversible actions. Confirm and Cancel carry `data-confirm` and `data-cancel`.

**`<ContextBlock>`** — a labelled block of revision context (Story, Acceptance criteria). Extra attributes splat, so `data-criteria` stays on the criteria block.

**`<EmptyState>`** — the only empty state: one title. Lists and side panels share it.

**`<ToastHost>`** — the one toast, mounted in the shell. Any page calls `IToast.Show`. A newer message replaces the one on screen, and the toast leaves on its own.

**`<RevisionContext>`** (`Components/Browse/`) — the Story and acceptance criteria section. Plan, review, and revision pages all use it; nobody re-implements it.

**`<PageHeader>`** (`Components/Browse/`) — the one page header; see Page header below. `<RevisionMeta>` fills its meta line for a revision: `agent · model · date`, with the attribution in `data-written-by`, then `Changes since v2` (`data-view-changes`) when the revision has a parent. The version shows in the revision dropdown, not here.

**`<ChangesView>`** (`Components/Browse/`) — the changes page: the page header with From and To, `<SectionTree>` on the left, and `<SectionDiff>` on the right. `SectionChanges` is the one mapping from a section or line change to its `data-change` / `data-line` value, its letter, and its label. Tree entries are links with `aria-current`, so the list needs no script and the address keeps the selection.

**`<DocumentBoard>`** (`Components/Browse/`) — the three-column document shell: contents nav on the left, `Panels` slot on the right, document as child content. Review, plan, and revision pages share it. `PanelsCollapsed` renders `data-panels="collapsed"`, which gives the right column to the document at 1100px and up.

**`<AnnotateToolbar>`** (`Components/Review/`) — the selection popup, the only place annotation commands exist. Its four commands are one data table; the keyboard shortcuts in the footer mirror it.

**`<SearchDialog>`** (`Components/Layout/`) — the search dialog, opened from the Search button in the shared navigation or by Cmd+K or Ctrl+K, and mounted by `MainLayout` outside the header so it keeps the page tokens. It is a `<Dialog>` with one input (`data-search-input`, a combobox with `aria-activedescendant`) and results grouped Projects, Plans, and Documents (`data-search-group`). Each result is a link (`data-search-result`, the active one carries `data-active`); a plan or document result shows its project (`data-search-project`). Arrow Up and Arrow Down move the active result and wrap, Enter opens it, Escape or the backdrop closes. An empty query shows a hint (`data-search-hint`) and no results. `search.js` listens for the chord and clicks `[data-search-trigger]`.

**`<FolderCard>`**, **`<FolderTrail>`** (`Components/Folders/`) — a folder in the document list, and where the list is. The card opens the folder and carries its More actions menu (Rename, Move, Delete, hooks `data-rename-folder`, `data-move-folder`, `data-delete-folder`). The trail is a breadcrumb inside the list area, not in the page header; the document page header's breadcrumb carries the same folder path. A document card carries its own More actions menu (Move, Archive or Restore, Delete, hooks `data-move-document`, `data-archive-document`, `data-restore-document`, `data-delete-document`); `DocumentConfirmDialog` asks the same archive, restore, and delete questions there as on the document page. Document and folder cards can be dragged; folder cards and every trail step but the current one take the drop and carry `data-drop-target` while a card is over them. `DocumentList` owns the drag and raises one `CardDrop`, which the move picker uses too. `FolderNameDialog`, `FolderPickerDialog`, and `FolderDeleteDialog` are the folder dialogs; the picker is a `<Select>` of folder paths from `FolderPaths`, which leaves out a folder and everything inside it when that folder is the one moving or being deleted.

**`<DocumentStateBadges>`** (`Components/Browse/`) — the document states: Review open, Read-only, and Archived. The document title and the document list card both use it. Plans use `<PlanBadges>` in their title (Review open, Archived, and the agent/model count) and only Review open on their card. A document has no approval, so a revision's review status shows only in the revision dropdown. Accepting the newest revision closes its review, so Review open goes away.

**`StatusTone`** (`Components/Ui/`) — the one mapping between a review status, its display label, and its badge tone. Pages call `StatusTone.Label` / `StatusTone.Of`; views never switch on `ReviewStatus` themselves.

## Page header

Every plan, document, revision, review, and project page opens with `<PageHeader>`, in this order:

1. **Breadcrumb.** Projects, then the project. On the project page the project name is the current page, not a link. On a document page it continues with Documents and the document's folders, top first, each linking to that folder; the title is the `h1`.
2. **Title and state badges.** The `h1`, with the states that hold now inline after its text, wrapping with it: Review open, Read-only, Archived. A revision's review status is not a page state; it shows only in the revision dropdown. The review page shows its review status here.
3. **Meta line.** One muted line under the title: `agent · model · date` for a revision, then the link `Changes since v{parent}` to the changes page when the revision has a parent; the folder path for a project. It carries no version number. There is no separate Written by block.
4. **Actions on the right.** On a plan or document page at most four controls at 1100px and up: the revision dropdown, compact as `v3` with its name kept for screen readers; the Annotations toggle, an icon with the annotation count; the one primary action (Continue review); and last the `<OverflowMenu>`. Below 1100px the Contents toggle joins them, first in the row.

Downloads and secondary and destructive actions live only in the overflow menu, in this order: Download report (a plan only when the selected revision is approved), Download Markdown, Copy plan ID and Copy review ID (a plan, where copying works), Make read-only or Make editable and Move (a document), Archive or Restore, and Delete last under a divider. Below 700px the actions wrap under the title. The review page has no revision dropdown, because its revision is fixed, and no overflow menu: its row holds the panel toggles (Decisions as well when the review has questions), the copy icon, Exit review mode, and the review actions after it: Auto-close, Request changes, and Approve with Approve and Download report on a plan; Request changes and Accept on a document; below 1100px they collapse into one Actions flyout in that row. No page has a separate toolbar.

**Status badges.** A badge says something that is true now. Every list card shows its own status, because a filter does not imply it: Review open, Changes requested, or Approved on a plan (plus Archived); Review open, Read-only, or Archived on a document.

**One navigation level per view.** A view has at most one row of tabs. Status is a filter, shown as `<FilterChips>`, never a second tab row. On the project page Plans and Documents are the tabs; the status chips and the title filter share one line under them. A folder trail inside the Documents list (`Documents / Audits / 2026`) is location, not navigation: it sits above that line only while a folder is open, and folder cards sit at the top of the list itself.

**Empty panels collapse.** The right panel column takes space only when it has something in it. With no annotations (and no decisions on a review), the column collapses at 1100px and up. The Annotations toggle stays visible at every width: at 1100px and up it shows or collapses the column, below it opens the flyout. A new annotation opens the column again.

**Locked sections are tinted.** In a document review, a locked heading and every block under it up to the next heading sit in one `--lock-soft` tinted section (`data-locked-section`), and the heading carries a Locked chip (lock icon and text) beside the lock control. The text keeps full ink contrast; locking says the agent may not change it, not that it is unimportant. The chip is `data-annotation-extra`, so it never counts as source text.

**Inline code has no visible backticks.** The backtick runs stay in the DOM inside `.visually-hidden` spans (`data-code-tick`), because annotation offsets are source offsets and `selection.js` measures the DOM text. Never mark them `data-annotation-extra`. The contents nav and the downloaded report show the code without backticks.

## Downloaded reports

Reports are standalone HTML and cannot link `tokens.css`, so `PlanReportStyles` embeds its own `:root` block mirroring the light theme and uses `var()` everywhere else. `ReportStyleTests` pins every shared token to `tokens.css` and forbids color literals outside the report's `:root` block — change a token and the test tells you to update the report. A mermaid fence in that file is the SVG drawn at download, in the light theme. Enlarge opens that SVG in the same viewer as on the page: zoom, pan, and Recenter. The report inlines the viewer only when the revision contains a mermaid fence, and does not include the Mermaid bundle. A stored image is inlined and centered. That file does not include Enlarge or the image viewer.

## Where actions live

| Action | The one place |
| --- | --- |
| Continue a pending review | The plan page header (Continue review) |
| Continue a pending document review | The document page header (Continue review) |
| Make a document read-only, or lift it | The document page header's overflow menu (Make read-only, Make editable) |
| Archive, restore, or delete a plan or document | That page header's overflow menu, after confirmation. For a document, also the More actions menu on its card in the Documents list, with the same confirmations |
| Lock or unlock a heading and the text under it | The end of that heading in the document review. Hover or keyboard focus reveals it on a fine pointer; it stays visible on touch. A locked heading keeps an orange lock and a Locked chip visible. The text stays locked until the next heading |
| Exit review mode | The right of the review page header, in the same place as Continue review on the document page. It opens the plan or the document |
| Compare two revisions | Changes since v{parent}, a link at the end of the meta line in the plan, document, and review page headers when the revision has a parent. From and To in the changes page header choose another pair; Back to plan or Back to document returns |
| Download a plan report | The plan page header's overflow menu (Download report), first, when the selected revision is approved (the review page's Approve and Download is part of submitting a review) |
| Download a document report | The document page header's overflow menu (Download report), first. It saves the selected revision as standalone HTML |
| Download a revision as Markdown | The plan or document page header's overflow menu (Download Markdown), for the selected revision whatever its review status. It saves `.md`, or `.zip` with an `images/` folder when the revision shows stored images |
| Annotate (delete, replace, insert, comment) | The selection popup beside the quote. A locked block shows a toast instead of the popup |
| Submit review (approve or accept, request changes) | Review actions at the end of the review page header's action row; below 1100px, the Actions flyout in that row |
| Answer a decision | The decision dialog, opened from the card's Answer button |
| Enlarge a Mermaid diagram | Enlarge on that diagram. Zoom in, Zoom out, and Recenter are in the viewer; dragging pans |
| Enlarge an image | Enlarge on that image. The viewer is separate from the diagram viewer. A downloaded report shows the picture and has no Enlarge |
| Project edit, archive, delete | The project header, on both Plans and Documents: Edit is a button, Archive or Restore and Delete are in its overflow menu. Archive, restore, and delete ask for confirmation |
| Create a folder | New folder, a secondary button after the title filter in the Documents controls line. It adds to the folder on screen, then shows All on the first page with the title filter cleared so the new folder is in view. It is absent under Archived |
| Open a folder | Its card in the Documents list, a step of the folder trail, or a folder step in a document page's breadcrumb |
| Rename, move, or delete a folder | The More actions menu on that folder's card. Dragging the card onto another folder card or a folder trail step moves it too. An empty folder is deleted at once; a folder with contents asks whether to move or delete them |
| Move a document to a folder or the top | The document page header's overflow menu (Move), the More actions menu on its card in the Documents list, or dragging that card onto a folder card or a folder trail step |
| Filter a project list by status or title | The status chips and the search field on the line under the project's Plans and Documents row |
| Search projects, plans, and documents | The Search button in the shared navigation, or Cmd+K (Ctrl+K off macOS), on every page. Results open the project, plan, or document |
| Theme switch | The shared navigation |
| Copy a plan or review id | The plan page header's overflow menu (Copy plan ID, Copy review ID); the copy icon in the review and revision page headers, which have no overflow menu |
| Show or collapse the Annotations column | The Annotations toggle in the page header |
| Copy a heading's review id and block key | The copy icon at the start of that heading |
| Reply to an annotation | The reply field on that annotation card |
| Delete an annotation or a reply | Delete on that card, after the confirm dialog |
| Accept an agent note | The Accept pill on that agent note, which turns into Accepted |

The heading copy icon shows the tooltip “Copies the review id and this block id” before the click. Keyboard shortcuts (`d`, `r`, `s`, `c`) trigger the same popup commands; they are not separate UI.

## Layout

Breakpoints: 600px, 700px, 800px, and 1100px. From 800px the changes page puts the section tree beside the diff; below it the tree sits above, and a wide diff scrolls inside its panel. The only structural one is 1100px: below it side panels become flyouts and review submission moves into the Actions disclosure; at or above it the page is three columns. The shared navigation stays on one row at every width. Project browse puts the project header across the full width. Below it, one row links Plans and Documents with their counts, the current one underlined in the accent. Under that row, one line holds the status chips on the left and the title filter on the right. No page has a toolbar; page commands sit in the page header. A document page puts the revision dropdown in its header, in the same place as a plan page, and shows the document's states beside the title, never a revision's review status. The footer with keyboard hints shows on plan, revision, and review pages only.

## Accessibility

- Every dialog has `role="dialog"`, `aria-modal="true"`, and `aria-labelledby` pointing at its heading. Escape closes it.
- Buttons are native `<button>` elements with visible text; icon-only buttons keep an accessible name.
- Panel triggers expose `aria-expanded`; filter chips are a labelled group of buttons with `aria-pressed`.
- Alerts use `role="alert"`.
- Focus is always visible; never remove an outline without replacing it.
- Colour is never the only signal: badges and annotation marks pair colour with text or line style.

## Checklist for agents

1. Need a colour, shadow, z-index, spacing, radius, or font size? Use a token. Missing token? Add it to `tokens.css` (both themes) — never a literal elsewhere.
2. Need a button, badge, dialog, context block, or empty state? Use the component. Do not write the markup by hand.
3. Need a new action? Find its one place in the table above. If it has no place, add one place — not two.
4. Need a test or JS hook? Add a `data-*` attribute and leave existing ones alone.
5. Check both themes before handing work back.
6. `build/check.sh` must be green; it runs the style rules.
