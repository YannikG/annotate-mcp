# A good document revision

Check each point before you call `annotate_document` with `previousReviewId`.

- Every annotation is handled. Apply it, or tell the user why not when you send the new Review URL.
- Every answered decision fence is gone and its answer is written into the text. An open fence keeps the document from being accepted.
- Locked sections are unchanged: the heading, every block up to the next heading, their order, and the headings above them.
- Headings keep their text and order unless the feedback asks for a change. Renaming a heading gives it and every block under it new keys, and a locked heading cannot be renamed.
- Blocks are edited where they stand, not moved. An unchanged block keeps its key; an edited block keeps it only in the same place in the same section.
- `title` is left out, so the title stays. `summary` says in one line what changed in this revision, at most 300 characters.
- `folder` is left out; it only applies to the first revision.
- `previousReviewId` is the review id from the result you are answering.
- A small change to a long document goes as `edits` instead of `document`: each `oldText` copied exactly from the newest revision and long enough to occur once, `newText` the replacement, empty to delete. Edits apply in order, each to the text the ones before it left. A first revision, a rewrite, or a change to most of the text goes as the full `document`. Never send both.
- `agent` and `model` are sent again, and `cwd` is the same folder as before.
- Submit once per review, then send the new Review URL and wait again.
