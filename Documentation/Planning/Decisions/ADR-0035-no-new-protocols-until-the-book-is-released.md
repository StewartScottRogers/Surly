<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0035: No new protocols until the book is released

## Status

Accepted, 2026-12-29, by the author ("yes", to this question). Holds back ADR-0024 and ADR-0034 until then.

## Context

The author asked what it takes to get the book released. The rule is in `Book/book.yml`: every recipe is verified on Windows, Linux and macOS, the programs are no longer previews, and the author says yes. The recipes are nearly there. The programs are both previews, and the fitness review of Curl of 2026-12-27 says "not ready for release". Each new protocol adds recipes and another round of previews.

## Decision

1. No protocol is picked from `Book/references/candidate-protocols.yml` until the book's stage is `released`. The list stays, and research may still be added to it.
2. Surl and Curl are asked to work only towards a release that is not a preview: faults, not features.
3. The book follows their releases as before (ADR-0010). A recipe is added only when a protocol already in `protocols.yml` would be without its triplet (ADR-0023).
4. The steps are in `Documentation/Working/In-Progress.md`, under "The road to released".

## Consequences

- `Documentation/Planning/Protocols-In-Work/` stays empty until then.
- When to tag a version that is not a preview is the author's decision, for each program.
