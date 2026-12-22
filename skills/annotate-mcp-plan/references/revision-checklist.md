# A good plan revision

Check each point before you call `annotate_plan` with `previousReviewId`.

- Every annotation is handled. Apply it, or tell the user why not when you send the new Review URL.
- Every answered decision fence is gone and its answer is written into the plan as plain text. An open fence keeps the plan from being approved.
- Headings keep their text and order unless the feedback asks for a change. Renaming a heading gives it and every block under it new keys.
- Blocks are edited where they stand, not moved. An unchanged block keeps its key; an edited block keeps it only in the same place in the same section.
- `summary` says in one line what changed in this revision, at most 300 characters. Only the first revision's summary names the plan; later ones do not rename it.
- `previousReviewId` is the review id from the result you are answering.
- A small change to a long plan goes as `edits` instead of `plan`: each `oldText` copied exactly from the newest revision and long enough to occur once, `newText` the replacement, empty to delete. Edits apply in order, each to the text the ones before it left. A first revision, a rewrite, or a change to most of the text goes as the full `plan`. Never send both.
- `agent` and `model` are sent again, and `cwd` is the same folder as before. A different folder is refused.
- Submit once per review, then send the new Review URL and wait again.
