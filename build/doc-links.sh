#!/usr/bin/env bash
# Every relative Markdown link resolves to a file, and a #fragment to a heading in it.
# Every page under docs/ is reachable from docs/README.md.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"

python3 - "$root" <<'PY'
import pathlib
import re
import sys

root = pathlib.Path(sys.argv[1])
pages = [root / "README.md", root / "AGENTS.md"]
pages += sorted((root / "docs").rglob("*.md"))
pages += sorted((root / "skills").rglob("*.md"))

fence = re.compile(r"^ {0,3}(```|~~~).*?^ {0,3}\1", re.M | re.S)
code = re.compile(r"`+[^`\n]*`+")
link = re.compile(r"\[[^\]]*\]\(([^)\s]+)(?:\s+\"[^\"]*\")?\)")


def prose(path):
    return code.sub("", fence.sub("", path.read_text(encoding="utf-8")))


def slugs(path):
    found = set()
    for line in fence.sub("", path.read_text(encoding="utf-8")).splitlines():
        heading = re.match(r"^#{1,6}\s+(.*?)\s*#*\s*$", line)
        if heading:
            text = re.sub(r"[^\w\- ]", "", heading.group(1).replace("`", "").lower())
            found.add(text.replace(" ", "-"))
    return found


problems = []
edges = {}
for page in pages:
    edges[page] = set()
    for target in link.findall(prose(page)):
        if re.match(r"^[a-z][a-z0-9+.-]*:", target):
            continue
        path_part, _, fragment = target.partition("#")
        resolved = (page.parent / path_part).resolve() if path_part else page
        where = page.relative_to(root)
        if not resolved.exists():
            problems.append(f"{where}: {target} does not exist")
            continue
        edges[page].add(resolved)
        if fragment and resolved.suffix == ".md" and fragment not in slugs(resolved):
            problems.append(f"{where}: {target} names no heading")

start = (root / "docs" / "README.md").resolve()
seen = {start}
queue = [start]
while queue:
    current = queue.pop()
    for target in edges.get(current, ()):
        reached = sorted(target.rglob("*.md")) if target.is_dir() else [target]
        for page in reached:
            if page not in seen:
                seen.add(page)
                queue.append(page)

for page in sorted((root / "docs").rglob("*.md")):
    if page.resolve() not in seen:
        problems.append(f"{page.relative_to(root)} is not reachable from docs/README.md")

if problems:
    print("\n".join(problems), file=sys.stderr)
    sys.exit(1)
PY
