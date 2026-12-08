# Dashboard and projects

## Dashboard

![The dashboard with two pending plans and the headline numbers](../images/dashboard.webp)

The dashboard is the start page. Everything on it except the Projects table counts active projects only.

- **Pending plans** lists every plan whose newest revision still waits for a review, oldest first. A card opens the plan page, where Continue review takes you into the review.
- **Headline numbers:** Approval rate, First-pass approval, Time to decision (median, last 30 days), Feedback per change request (median annotations), and Activity (plans and revisions in the last 30 days).
- **Review outcomes** charts approvals and change requests by week.
- **Projects** lists every project, archived ones last, with its approval rate and revisions to approval. The Pending column counts plans whose newest revision is pending, so a plan counts once.
- **Agents** and **Models** show, per agent and per model, the revisions and plans it wrote, its approval rate, first-pass approval, and rounds to approval.
- **Switches** lists plans whose agent or model changed between revisions.

## Projects

A project groups plans and documents by the working directory the agent sent (`cwd`). Projects in the top navigation lists them all.

![A project's plan list with the status chips](../images/project.webp)

The project page shows the folder path under the name and two tabs, Plans and Documents, each with the number of items that are not archived.

- Status chips filter the list. Plans: Review open (chosen when the page opens), All, Changes requested, Approved, Archived. All never includes archived plans or documents. Documents: All, Review open, Read-only, Archived.
- Filter by title narrows the list.
- A plan shows once, by the review of its newest revision. Lists show 20 items a page.
- Edit renames the project. The display name changes; the folder path does not.
- More actions archives, restores, or deletes the project. Delete removes every plan, document, and review in it.

While a project, a plan, or a document is archived, the agent cannot add revisions to it and is told to ask you. Restore it, or let the agent start a new one.

Documents can also sit in folders: see [Review a document](review-a-document.md#folders).

## Search

Press Cmd+K (Ctrl+K on Windows and Linux) on any page, or choose Search in the top navigation, to jump to a project, a plan, or a document.

- Type a few letters of a name or title. The letters must appear in that order but need not touch: `qtrbud` finds Quarterly budget review. Case does not matter, and `übersicht` finds Übersicht.
- Results are grouped as Projects, Plans, and Documents, up to five in each, best match first. A plan or document shows its project.
- Arrow Down and Arrow Up move through the results, Enter opens the active one, and Escape closes the dialog.
- Only names and titles are searched, not the text inside. Archived projects, plans, and documents, and everything in an archived project, are left out.
