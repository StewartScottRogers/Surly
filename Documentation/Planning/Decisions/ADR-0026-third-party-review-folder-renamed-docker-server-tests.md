<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0026: The ThirdPartyReview folder is renamed DockerServerTests

## Status

Accepted, 2026-12-10, by the author ("Rename both the folder and the solution \"ThirdPartyReview\" To DockerServerTests"). Amends the folder name of ADR-0017; nothing else in it or ADR-0015 changes.

## Decision

1. **The folder is `DockerServerTests/`.** Its files moved with `git mv`, so `git log --follow` on a file still reaches its earlier history.
2. **Its placeholder project follows it.** `ThirdPartyReview.shproj` and `.projitems` are `DockerServerTests.shproj` and `.projitems`, root namespace `DockerServerTests`, same project GUID, and `Surly.slnx` points at the new path.
3. **Every current path that names the folder is changed:** Surly's `CLAUDE.md`, `README.md` and `LICENSE.md`; the folder's `CLAUDE.md`, its `hrdrClaudeNative.cmd`, and the `docker run` examples in `docker/bind9`, `docker/flashmq` and `docker/knot-resolver`.
4. **History keeps the old names.** ADR-0015, ADR-0017, commit messages and the reports say `Curl.ThirdPartyReview` or `ThirdPartyReview` where that was the name.

## Consequences

- A Claude session must start in `DockerServerTests\` (`RunClaude.cmd` or `hrdrClaudeNative.cmd` there) for the folder's `CLAUDE.md` to govern it.
- An empty `ThirdPartyReview\` may be left on a machine where a running session held it open during the move; it can be deleted by hand.
