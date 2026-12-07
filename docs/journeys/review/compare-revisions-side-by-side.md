---
status: accepted
sources:
  - https://github.com/YannikG/annotate-mcp/issues/41
---

# Compare revisions side by side

As a reviewer, I see what changed between two revisions section by section, so I review only what the agent touched.

## Steps

1. Open a plan, a document, or a review on a revision that has a parent, and choose Changes since v{parent} under the title.
2. The changes page compares that revision with its parent. A tree on the left lists every top-level section, marked Added, Modified, Deleted, or Unchanged, with the lines added and removed. Unchanged sections fold into an "N unchanged" group.
3. The first changed section shows on the right: the old Markdown on the left, the new on the right, with line numbers and the changed words marked inside changed lines.
4. Choose another section in the tree. The address keeps it, so a reload or a shared link opens the same section.
5. Pick other revisions in From and To to compare any two. Back to plan or Back to document returns to the page.

Spec: [docs/specs/review/compare-revisions-side-by-side.md](../../specs/review/compare-revisions-side-by-side.md)
