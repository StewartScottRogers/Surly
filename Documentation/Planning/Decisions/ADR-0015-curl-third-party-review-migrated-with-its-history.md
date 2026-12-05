<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0015: Curl.ThirdPartyReview is migrated into Surly with its history; all rights reserved

## Status

Accepted, 2026-12-05, by the author ("I need to move the Curl.ThirdPartyReview into the Surly repo so that I can delete the original Curl.ThirdPartyReview repo"; "yes, make it public, all rights reserved"). Settles the open "migration method" question for this folder, and sets the method the two programs will follow.

## Context

`StewartScottRogers/Curl.ThirdPartyReview` is the private workspace for outside fitness reviews of the .NET Curl port against C curl: a `CLAUDE.md` that is the whole method, the reports in `reports/`, and about 70 Docker test servers in `docker/`. Surly has held a placeholder folder for it since ADR-0001, and `LICENSE.md` left its terms to be chosen at migration. The author wants the separate repository gone. Surly is public; the review repository was private, and 5 of its 40 commits had never been pushed to it.

## Decision

1. **The whole history moves, under the folder.** The 40 commits (2026-11-11 to 2026-12-04) were taken from the local clone, which held the 5 unpushed ones, rewritten with `git filter-branch --index-filter` so that every path is under `Curl.ThirdPartyReview/`, and merged into Surly with `--allow-unrelated-histories`. Dates, authors and messages are unchanged; commit identifiers change. `git log` and `git blame` on a file in the folder show its full history.
2. **Not `git subtree add`.** A subtree merge keeps the old commits with their paths at the root, so a file's history stops at the merge unless a reader knows to look for the old path.
3. **It is public, and all rights reserved.** Copyright © 2026 Stewart Rogers; no licence is granted, as for everything in Surly outside the open-source folders. Before the merge every commit was searched for private keys, tokens, real e-mail addresses and local paths: the two private keys are the published RFC 9421 Appendix B.1.4 test key, the passwords are fixed logins of local test servers, and the author address is GitHub's no-reply address.
4. **What was never committed stays behind.** The session database (`data/`) and the generated TLS certificates and keys under `docker/` were ignored files in the old clone, and are ignored here by the folder's own `.gitignore`.
5. **The folder keeps its own method.** Its `CLAUDE.md` still governs work in it, with a note that it now lives in Surly, that a commit goes to Surly, and that whatever is pushed is public. The placeholder `.shproj` and `.projitems` stay, so the folder still shows in `Surly.slnx`.
6. **The old repository may be deleted** once this merge is on GitHub. It had no issues, pull requests, releases or tags. Deleting it is the author's act, not an agent's.

## Consequences

- `Curl/` and `Surl/` migrate the same way when their time comes: history rewritten under the folder, then merged.
- A fitness review is now public the moment it is pushed.
