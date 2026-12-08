# Troubleshooting

## `docker pull` says `denied` or `not found`

The tag you asked for does not exist. Pick one from the [releases page](https://github.com/YannikG/annotate-mcp/releases), use `latest`, or [build from source](../development/README.md#build-from-source).

## Port 24173 is already in use

Another Annotate is probably running, for example an older container or `dotnet run` from a clone. `docker ps` lists containers; `docker rm -f annotate` removes the old one.

To run on another port, change only the left side of the mapping, for example `-p 127.0.0.1:24180:24173`, and use `http://127.0.0.1:24180/mcp` in the agent's MCP settings. Review links follow the address the agent used.

## The page answers 400, or the agent gets "the review host must be loopback"

Annotate only answers requests addressed to `localhost`, `127.0.0.1`, or `::1`. Open it and connect the agent through one of those, not a host name or a network address.

## The agent does not see the tools

Check that the server runs: http://127.0.0.1:24173 should show the dashboard. For Claude Code, `claude mcp list` should show `annotate` connected, and an entry in `~/.claude.json` needs `"type": "http"`. The page for [your agent](../installation/README.md#agents) has the exact setup.

## "Story URL host is not allowed."

With no story hosts set, every story link is refused. Add the host as `Annotate__TrustedStoryDomains__0` (then `__1`, and so on) and recreate the container; see [story hosts](../installation/README.md#story-hosts). A host matches exactly: `docs.example.com` and `example.com` are separate entries.

## "Title names a revision. Name the topic and leave the revision number out."

A document title stays the same across revisions, so a title that names a revision is refused: "Rev. 3", "Revision II", or "Draft 2" anywhere, and "v3" or "Version 2" at its start or end. Leave the title out to keep the current one.

## "This plan is archived." or "This project got archived."

The agent tried to add a revision to something you archived. Restore the plan or the project from its More actions menu, or let the agent start a new plan.

## "Document is read-only."

The document was made read-only. Choose More actions → Make editable on the document page if it should take new revisions.

## "A locked block was changed."

The revision touched a section you locked. Unlock it in the review, or ask the agent to leave that section as it is.

## "Folder does not match the plan's project."

The revision came from another working directory than the plan's project. The agent must send the same `cwd` it used for the first revision.

## Approve or Accept stays greyed out

Delete the remaining annotations first. A plan with a decision block cannot be approved at all; answer it and request changes.
