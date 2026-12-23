<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0033: The repository carries everything the work needs

## Status

Accepted, 2026-12-23, at the author's direction.

## Context

The author works from more than one computer, starts on new ones and retires old ones for good. Standing rules, the re-pin steps, known flaky recipes and the state of unfinished work were kept in an AI session's memory, in one user's folder on one computer. The rule that hides `.rel/` from git was in that clone's own `.git/info/exclude`. The film scripts looked for the repositories in `Z:/repos`.

## Decision

1. **A clone is enough.** Any computer can be set up from this repository and its documents, and any can be retired without losing work.
2. **`Documentation/Working/`** holds what a session has to know that no other document covers: standing rules, procedures, lessons and unfinished work. Its `README.md` has the steps to start on a computer and to retire one.
3. **A session's memory is a cache.** A lasting fact goes in the repository first. Where the two disagree, the repository is right.
4. **No tracked file depends on one computer.** Paths are relative to the repository; the Curl and Surl checkouts are its siblings. Ignore rules go in `.gitignore`.
5. **What is not tracked can be made again** by a tracked script.
6. **The repository is public**, so secrets and personal details stay out. A person's own Claude settings stay with the person.

## Alternatives rejected

- **Copy the memory folder in as it is.** It holds session names, local paths and history that no reader needs, and the repository is public.
- **Put it all in `CLAUDE.md`.** Every session loads that file whole; most need only a part.

## Consequences

- `CLAUDE.md` points to the folder, so a session on a new computer finds it.
- Unfinished work is written down when it stops, not only when it ends.
- Finished reports, tasks and earlier records keep the paths they were written with.
