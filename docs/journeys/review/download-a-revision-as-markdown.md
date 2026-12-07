---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/38
---

# Download a revision as Markdown

As a reviewer, I save the revision I am reading as the Markdown the agent submitted, so I can keep it or hand it on without Annotate.

## Steps

1. Open a plan or a document. Choose a revision in the revision dropdown, approved or not.
2. Open More actions in the page header and choose Download Markdown.
3. Without stored images the browser saves `plan.md` or `document.md`: the revision's Markdown, unchanged, except that numbered references, figures, and tables show the numbers the page shows.
4. With stored images it saves `plan.zip` or `document.zip`. Unzip it and open the Markdown file next to its `images/` folder. The pictures show.

Spec: [docs/specs/review/download-a-revision-as-markdown.md](../../specs/review/download-a-revision-as-markdown.md)
