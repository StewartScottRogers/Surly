<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0018: A task's lint and build gates read only its own recipe

## Status

Accepted, 2026-12-05, by the author ("fix the gate"). Amends the gates of ADR-0006 for recipe, revision and review tasks; the gates of the other kinds do not change.

## Context

The lint gate ran `lint.py` over the whole book, and `build.py --only <key>` still read every recipe's `recipe.yml` to write the book's spine and index. With two lanes, or two runners, working at once, one lane's half-written `recipe.yml` failed every other lane's gates. On 2026-12-05 that parked 76 review tasks after two tries each, although none of them had a fault of its own.

## Decision

1. **The lint gate is `lint.py <key>`** (`lint_one` in `Factory/factory.py`), the task's own recipe, before the review and again after a reviewer's changes. `lint.py` already read only the keys it was given; cross-references still check against every recipe folder's name, not its spec.
2. **`build.py --only <key>` reads only those recipes.** It renders their pages and no longer writes `spine.adoc`, `index.json` or `by-protocol.adoc`, which cover the whole book and are written only by a whole build.
3. **The whole book is linted and built once at the end of a shift**, as it was already built. A whole-book fault shows there, in the shift's output, without failing any task.

## Consequences

- A lane can no longer park another lane's tasks through a file it is still writing.
- A fault that only the whole-book lint finds (the protocol list, or a recipe left half-written) is reported once at the end of the shift, not as a task failure; whoever reads the shift's output acts on it.
- After `build.py --only`, `Book/generated/index.json` is whatever the last whole build wrote.
