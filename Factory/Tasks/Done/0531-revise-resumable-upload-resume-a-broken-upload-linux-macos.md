# Revise resumable-upload-resume-a-broken-upload: pass on Linux and macOS
key: revise-resumable-upload-resume-a-broken-upload-linux-macos
kind: revision
recipe: resumable-upload-resume-a-broken-upload
depends: []
status: done
## Why
In CI run 48896643225 (branch `verify-run/curl-preview-19`), the first runs of this batch-18 recipe on all three platforms, it breaks outside Windows. On Linux and macOS, case `tus-requests` shows `* Recv failure: Connection reset by peer` after the first `PATCH`, so the exchange differs from Windows: the stand-in upload server's broken connection is seen differently there. A Windows lane cannot run it there: read the failing jobs' logs (`gh run view 48896643225 --log-failed`, or `gh api repos/StewartScottRogers/Surly/actions/jobs/<job id>/logs`) for the whole output, and change the recipe so its claims hold on all three platforms, naming the platform where they differ. The next CI run is the proof.

If the difference is a Curl fault rather than a platform difference, write it in `Factory/Decisions-Inbox.md` for the planner to file. Change only what the platforms need; keep the recipe's task, title and other cases.
## Acceptance
- [ ] The claims hold on Linux, macOS and Windows, by the CI log, with any platform difference named in the case id and the prose
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48896643225 (branch `verify-run/curl-preview-19`).
- 2026-12-11 17:43 lane-1: started as author
- 2026-12-11 lane-1: read CI jobs 150376758855 (ubuntu) and 150376758998 (macos): the only difference from Windows is the wording curl prints for the reset, `* Recv failure: Connection reset by peer` (Linux, macOS) against `Connection was reset` (Windows); the exchange itself (OPTIONS, POST, PATCH 0, HEAD 40, PATCH 40, offset 110) matched. Not a Curl fault: curl prints the OS's own error text. Split case `tus-requests` into `tus-requests-linux-macos` and `tus-requests-windows` (`platforms:` filters), named the difference in recipe.adoc and the header comment. Local verify (Windows, .rel/p34): verified; lint's one finding is the allowed forward reference; build --only clean. No defaults taken, nothing inboxed. Left unticked: the CI proof on Linux/macOS (next CI run) and the fresh review (runner's reviewer lane).
- 2026-12-11 17:46 lane-1: verify resumable-upload-resume-a-broken-upload: exit 0: resumable-upload-resume-a-broken-upload: verified
- 2026-12-11 17:46 lane-1: review of resumable-upload-resume-a-broken-upload: a separate reviewer run started
- 2026-12-11 17:47 lane-1: review of resumable-upload-resume-a-broken-upload: the reviewer run ended after 1 min, exit 0
- 2026-12-11 17:47 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 17:47 lane-1: verify resumable-upload-resume-a-broken-upload: exit 0: resumable-upload-resume-a-broken-upload: verified
- 2026-12-11 17:47 lane-1: gates passed; done
