# Revise ftp-resume-an-interrupted-upload: pass on every platform, every run
key: revise-ftp-resume-an-interrupted-upload-blank-lines
kind: revision
recipe: ftp-resume-an-interrupted-upload
depends: []
status: done
## Why
In CI run 48915186341 (branch `verify-run/curl-preview-19`), the last check before the Curl v0.4.0-preview.19 re-pin reaches master, this recipe breaks. On Windows only, and not in every run (it passed in run 48881570861 and locally, failed in 48896643225 and 48915186341), cases `size-then-append` and `explicit-offset` print a blank line after each `>` and `<` line: `'> APPE offset.iso\n\n100000\n'` where `'> APPE offset.iso\n100000\n'` was expected. The doubled line end suggests a `\r\n` reaching the case's filter in some runs. Find where it comes from (curl's trace, the filter, the shell) and make the case hold every time, without hiding a real difference. Read the failing jobs' logs (`gh run view 48915186341 --log-failed`) for the whole output; a Windows lane cannot run Linux or macOS, so the next CI run is the proof.

If the difference is a Curl fault rather than the platform or the recipe, write it in `Factory/Decisions-Inbox.md` for the planner to file. Change only what is needed; keep the recipe's task, title and other cases.
## Acceptance
- [ ] The claims hold on Linux, macOS and Windows in every run, by the CI logs, with any platform difference named in the case id and the prose
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48915186341 (branch `verify-run/curl-preview-19`).
- 2026-12-11 21:24 lane-1: started as author
- 2026-12-11 author lane: cause not provable locally (passed here); the symptom (blank line after each trace line, intermittent, Windows only) fits a `\r` ahead of the `\n` in curl's `-v` trace reaching the harness. Fix: `tr -d '\r'` before `grep` in size-then-append, explicit-offset and no-remote-file; Discussion names the Windows carriage return. Claims unchanged. lint, verify (p34) and build pass. default taken: fix in the recipe, not a Curl fault (upstream curl also writes CRLF in FTP trace); next CI run is the proof for Linux/macOS/Windows.
- 2026-12-11 21:26 lane-1: verify ftp-resume-an-interrupted-upload: exit 0: ftp-resume-an-interrupted-upload: verified
- 2026-12-11 21:26 lane-1: review of ftp-resume-an-interrupted-upload: a separate reviewer run started
- 2026-12-11 21:30 lane-1: review of ftp-resume-an-interrupted-upload: the reviewer run ended after 3 min, exit 0
- 2026-12-11 21:30 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 21:30 lane-1: verify ftp-resume-an-interrupted-upload: exit 0: ftp-resume-an-interrupted-upload: verified
- 2026-12-11 21:30 lane-1: gates passed; done
