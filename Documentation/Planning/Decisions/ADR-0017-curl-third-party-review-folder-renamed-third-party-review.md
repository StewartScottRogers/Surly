<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0017: The Curl.ThirdPartyReview folder is renamed ThirdPartyReview

## Status

Accepted, 2026-12-05, by the author ("Change the Curl.ThirdPartyReview to ThirdPartyReview in the Curl.ThirdPartyReview folder. Make sure everything has the correct paths"; "approved"). Amends the folder name of ADR-0015; nothing else in it changes.

## Context

ADR-0015 merged the review repository `Curl.ThirdPartyReview` into Surly under a folder of the same name. Inside a monorepo whose top-level folders are `Book/`, `Curl/`, `Surl/`, `Documentation/` and `Factory/`, the `Curl.` prefix only repeated the repository's old name.

## Decision

1. **The folder is `ThirdPartyReview/`.** Its files moved with `git mv`, so `git log --follow` on a file reaches its history from before the move and from the old repository.
2. **Its placeholder project follows it.** `Curl.ThirdPartyReview.shproj` and `.projitems` are `ThirdPartyReview.shproj` and `.projitems`, root namespace `ThirdPartyReview`, and `Surly.slnx` points at the new path.
3. **Every path that names the folder is changed:** Surly's `CLAUDE.md`, `README.md` and `LICENSE.md`; the folder's `CLAUDE.md`, its `hrdrClaudeNative.cmd` (which opens Claude in the folder) and the `docker run` examples in `docker/bind9`, `docker/flashmq` and `docker/knot-resolver`, whose absolute paths still named the pre-merge clone.
4. **History keeps the old name.** ADR-0015, commit messages and the reports say `Curl.ThirdPartyReview` where that was the name. The old GitHub repository `StewartScottRogers/Curl.ThirdPartyReview` keeps its name until the author deletes it.

## Consequences

- A Claude session must start in `ThirdPartyReview\` (`RunClaude.cmd` or `hrdrClaudeNative.cmd` there) for the folder's `CLAUDE.md` to govern it.
- An empty `Curl.ThirdPartyReview\` may be left on a machine where a running session held it open during the move; git does not track empty folders, so it can be deleted by hand.
