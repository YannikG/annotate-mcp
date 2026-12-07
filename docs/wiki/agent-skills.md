# Agent skills

The repository ships two Agent Skills under [`skills/`](../../skills). They teach an agent the details of writing for Annotate: what to send, what the results mean, and what a good revision keeps. An agent loads a skill only when its task matches.

| Skill | Use it for |
| --- | --- |
| [`annotate-mcp-plan`](../../skills/annotate-mcp-plan/SKILL.md) | A plan the person approves before the agent implements it: `annotate_plan`, `await_plan_review`, revising with `previousReviewId`, reading feedback and decision answers, `annotate_block`, `archive_plan`. |
| [`annotate-mcp-document`](../../skills/annotate-mcp-document/SKILL.md) | An audit, report, analysis, or concept that stays open: `annotate_document`, `await_document_review`, a stable title, a folder, accepted, changes requested, read-only, and locked sections. |

Each skill is a folder with a `SKILL.md` and a `references/` folder. Only the short description in the `SKILL.md` header is always in the agent's context. The body loads when the skill is used, and a reference file loads only when the body points to it. Each folder stands alone, so the document skill keeps a short copy of the Markdown notes instead of linking into the plan skill.

`get_plan_markdown_guide` stays the syntax reference. The skills tell the agent to call it and do not repeat it.

## Install

The skills only help once the MCP server is connected. Wire that first from the [installation guide](../installation/README.md#agents).

For Claude Code, copy or link both folders into `~/.claude/skills/`, or into `.claude/skills/` of one repository:

```bash
mkdir -p ~/.claude/skills
ln -s "$PWD/skills/annotate-mcp-plan" ~/.claude/skills/annotate-mcp-plan
ln -s "$PWD/skills/annotate-mcp-document" ~/.claude/skills/annotate-mcp-document
```

Run that from a clone of this repository. A link follows `git pull`; a copy does not.

Another client that reads Agent Skills takes the same folders. Point it at `skills/annotate-mcp-plan` and `skills/annotate-mcp-document`, or copy them where that client looks for skills.
