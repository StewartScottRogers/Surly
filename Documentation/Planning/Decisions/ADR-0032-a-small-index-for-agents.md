<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0032: A small index for agents, and side effects in the full one

## Status

Accepted, 2026-12-13, at the author's "file them" (factory task `publish-a-small-index-for-agents`). Extends ADR-0020.

## Context

`index.jsonl` was 3.2 MB (488 KB compressed). Most of it is claims, and addresses that follow from the key. GitHub Pages serves `.jsonl` as `application/octet-stream`, which some fetch tools refuse. Neither index carried `sideEffects`, although `llms.txt` tells an agent to read it before running a recipe: filtering on it meant one fetch per recipe.

## Decision

1. **`index-small.json`** beside the full index. The `.json` name makes GitHub Pages serve it as `application/json`. One entry per recipe: `key`, `title`, `protocols`, `surface`, `status`, `curl`, `networkScope`. The addresses are given once, as templates with `{key}`.
2. **Entries are objects with named fields**, not positional rows: an agent can filter them without reading the schema, and the file stays under its 400 KB target.
3. **The full index entry gains `sideEffects`**, without the record's `derived` note, which the schema states. Nothing is removed.
4. **`llms.txt` offers the small index first** and gives both sizes, measured by the build.
5. **The schema describes both** (`$defs/smallIndex`, `$defs/indexEntry`). `recordVersion` becomes 1.3: fields are added and none changes.

## Alternatives rejected

- **Trim `index.json` instead.** It would remove fields that agents and the site's own tools already read.
- **Plain text, one line per recipe.** Smaller, but titles and protocol lists would need a format of their own to parse.

## Consequences

- A new field belongs in the small index only if an agent needs it to pick a recipe.
