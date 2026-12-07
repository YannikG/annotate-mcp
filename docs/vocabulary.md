# Vocabulary

## Design words

**Module.** Anything with an interface and an implementation.

**Interface.** Everything a caller must know: types, invariants, order, errors, configuration, and cost.

**Implementation.** The body behind an interface.

**Seam.** Where the interface lives so behaviour can change without editing the caller.

**Adapter.** A concrete type satisfying an interface at a seam.

**Depth.** Behaviour per unit of interface.

**Leverage.** What callers get from depth.

**Locality.** What maintainers get from depth: one place to change.

## Product words

**Dashboard.** The start page. It lists pending plans from active projects, summarises review outcomes, and lists every project.

**Attribution.** The agent, model, and MCP client recorded on one revision.

**Project.** A group of plans and documents keyed by a normalised folder path. The display name can be renamed. The path cannot.

**Plan.** A titled sequence of revisions in one project. It can be archived, which removes it from the active lists until it is restored, or deleted, which removes it and its reviews.

**Document.** A titled sequence of revisions in one project, meant to stay open across many rounds. It can be archived or deleted. It has no approval: a person accepts a revision, which closes that review and leaves the document editable. Read-only freezes it until a person lifts that. Locking a heading keeps that heading and the text under it, until the next heading.

**Folder.** A named place in a project's document library. It holds documents and child folders; plans never sit in one. A document with no folder sits at the top of the library. Folder names are unique among siblings, ignoring case.

**Revision.** An immutable Markdown snapshot numbered 1..n.

**Block.** A top-level Markdown block stored with a revision.

**Block key.** A stable id reused across revisions when the block is unchanged or edited in place.

**Section.** On the changes page, a level-1 heading and everything up to the next level-1 heading, or the Preamble before the first. A locked section is different: it ends at the next heading of any level.

**Section change.** How a section differs between two revisions: Added, Modified, Deleted, or Unchanged. Modified lines are compared word by word.

**Image.** A picture stored for one plan or one document. A revision names one version with `annotate-image:{id}/{version}`.

**Image version.** One byte sequence of an image, numbered from 1. The same bytes are not stored again. A different picture is appended only when the agent says it is a new version.

**Reference.** An IEEE-style source entry defined by a `[^key]: entry` line. It is numbered by its first citation and listed under References at the end. A definition that nothing cites is listed as Not cited.

**Citation.** A `[^key]` in text, shown as the reference's number, `[1]`.

**Figure caption.** A `Figure: <caption>` paragraph right after an image paragraph or a mermaid fence, shown below it as `Fig. 1.` and the caption.

**Table caption.** A `Table: <title>` paragraph right before a table, shown above it as `TABLE I` and the title.

**Cross-reference.** A `[@fig:key]` or `[@tab:key]` in text, shown as `Fig. 1` or `Table I` and linking to that figure or table.

**Review.** A decision record for exactly one revision.

**Accept.** The decision that closes a document review without feedback. It is stored as the approved review status and shown as Accepted on a document. The document stays editable, unlike Read-only. A plan is approved, never accepted.

**Annotation.** A deletion, replacement, insertion, or comment. A deletion, replacement, or insertion is anchored to a selected phrase. A person comments on a selected phrase. A block comment comes from an agent.

**Reply.** A direct child of one annotation. A reply has no children.

**Agent note.** A block comment from an agent. A person toggles it between accept and not accept while the review is pending.

**Annotation draft.** An annotation saved against a pending review. It survives navigation but has not been submitted as feedback.

**Decision fence.** A `decision` code block asking one question.

**Feedback.** Text returned to the agent after changes are requested.

**Story link.** An optional absolute URL above the plan.

**Acceptance criteria.** Optional text above the plan. It is not annotatable.

**Composition root.** Annotate.Web, the only project that wires features.

**Shared project.** Listed in `build/shared-projects.txt`. Features may reference it. Features never reference each other.
