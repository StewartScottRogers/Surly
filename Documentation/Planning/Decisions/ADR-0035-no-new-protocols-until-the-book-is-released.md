<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0035: No new protocols until the book is released

## Status

Accepted, 2026-12-29, by the author ("yes", to this question), amended the same day (the last section). Holds back ADR-0024 and ADR-0034 until then.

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

## Amendment, 2026-12-29

By the author ("change from BETA to RELEASED. Make the versioning 1.0.0 not v0.4.0"):

1. The book's stage is `released` now, ahead of the programs' own release. It is still pinned to previews, and says so where it names the versions.
2. The next numbered version of Surl and of Curl is 1.0.0, not 0.4.0. No `Surly.*` package on nuget.org had that version on this day.
3. New protocols stay on hold until both programs have released 1.0.0 and the book is on it: the reason for the hold is the programs.
