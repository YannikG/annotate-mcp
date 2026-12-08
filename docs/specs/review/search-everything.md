---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/79
---

# Spec: Search projects, plans, and documents

## Must

- Open the search dialog on every page from the Search button in the shared navigation, and from Cmd+K on macOS or Ctrl+K elsewhere. The chord is cancelled, so the browser's own Ctrl+K or Cmd+K does not run. Pressing it while the dialog is open does nothing more.
- Put the cursor in the dialog's field when it opens.
- Search project display names, plan titles, and document titles across all projects. Content is never searched.
- Match when the query's characters, whitespace ignored, appear in order in the text. Compare case-folded beyond ASCII, so `übersicht` finds Übersicht. Do not correct typos.
- Score a match higher for characters that sit next to each other, for characters that start a word, and for a match at the start of the text. List the best match first, and the newest update first among equal scores.
- Filter, order, and limit in SQLite. No search index and no migration.
- Show up to 5 results in each group, in the order Projects, Plans, Documents. Leave a group out when it has no match.
- Show a plan or document result with its project's name. A result opens `/projects/{id}`, `/plans/{id}`, or `/documents/{id}`.
- Leave out archived projects, archived plans, archived documents, and the plans and documents of an archived project.
- Show a hint and no results while the query is empty. Say so when a query matches nothing.
- Move the active result with Arrow Down and Arrow Up, wrapping at the ends. Open it with Enter. Close the dialog with Escape or the backdrop.
- Let only the newest query replace the results while typing.

## Must not

- Search the text of plans or documents.
- Load every row into the app and filter there.
- Let the letters `d`, `r`, `s`, and `c` typed into the field trigger the review page's annotation shortcuts.
- Show a second place for the same action. The Search button and the chord open the same dialog.

## Flow

Any page → Cmd+K or Search → type letters → grouped results → Arrow keys → Enter → the project, plan, or document opens and the dialog closes.

Escape or the backdrop → the dialog closes and the page stays as it was.

## Verification

Submit a document titled Zephyr ledger audit, press Cmd+K on the Projects page, type `zphrldg`, see the document with its project name, press Enter, and land on its page. Archive the document and see it gone from the results. Open a plan's review page, select a paragraph, open search, type `drsc`, and see the text in the field and no annotation made. `tests/Annotate.Web.Tests/FuzzyScoreTests.cs`, `tests/Annotate.Web.Tests/GlobalSearchQueryTests.cs`, `tests/Annotate.Web.Tests/SearchDialogTests.cs`, and `tests/Annotate.E2E.Tests/SearchTests.cs` cover these.
