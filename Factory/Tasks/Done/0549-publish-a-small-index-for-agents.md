# Publish a small index an agent can read, with side effects
key: publish-a-small-index-for-agents
kind: factory
depends: [mark-recipes-that-need-surlys-own-curl]
status: done
## Why
`index.jsonl` is 3.2 MB (488 KB compressed on 2026-12-13). Its size is mostly claims and addresses that follow from the key. GitHub Pages serves it as `application/octet-stream`, which some fetch tools refuse. Neither index carries `sideEffects`, though `llms.txt` tells an agent to read it before running anything: to filter on it, an agent must fetch each recipe's record.
## Acceptance
- [x] A small index is published beside the full one, under a name GitHub Pages serves as JSON or text, with at least key, title, protocols, surface, status and network scope per recipe
- [x] It leaves out what follows from the key, and says once how to build the addresses; its size is recorded in the Log, with 400 KB uncompressed as the target
- [x] The full index entry carries `sideEffects`; nothing is removed from it
- [x] `llms.txt` offers the small index first and gives both sizes; the schema describes the new entry
- [x] `lint.py`, `verify.py` and `build.py` pass on the existing recipes
## Log
- 2026-12-13 planner (interactive, at the author's "file them"): written from an AI-agent usability audit of the published site.
- 2026-12-13 19:22 lane-2: started as mechanic
- 2026-12-13 lane-2 (mechanic): done. New `index-small.json` (ADR-0032): key, title, protocols, surface, status, curl, networkScope, and the address templates once. Served as `.json`. Size for 1178 recipes: **241,717 bytes** uncompressed (target 400 KB), 26 KB gzipped. `index.json` and `index.jsonl` entries gain `sideEffects` (without the `derived` note) and grow from 3.18 to 3.45 MB; nothing removed. `llms.txt` offers the small index first with both sizes; the schema has `$defs/smallIndex`; `recordVersion` 1.3. `lint.py` 0 findings; `build.py` and `site.py` exit 0, all links resolve; `verify.py --no-write -j 4`, whole book, pinned p36, on Windows: 1178 of 1178 verified. Every entry of both indexes, and one record, validated against the schema with `jsonschema`. Defaults taken: entries are objects, not positional rows; `curl` is included. Not done: the cover's "For agents" list in `Book/site/template.html` does not name the small index, because `Book/site/` is outside what a mechanic may change (inbox). `site.py` rewrote `Book/dist/pitch.*`; restored.
- 2026-12-13 20:35 lane-2: gates passed; done
