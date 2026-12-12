# Revise ftp-resume-an-interrupted-upload: pass on every platform, every run
key: revise-ftp-resume-an-interrupted-upload-blank-lines
kind: revision
recipe: ftp-resume-an-interrupted-upload
depends: []
status: ready
## Why
In CI run 48915186341 (branch `verify-run/curl-preview-19`), the last check before the Curl v0.4.0-preview.19 re-pin reaches master, this recipe breaks. On Windows only, and not in every run (it passed in run 48881570861 and locally, failed in 48896643225 and 48915186341), cases `size-then-append` and `explicit-offset` print a blank line after each `>` and `<` line: `'> APPE offset.iso\n\n100000\n'` where `'> APPE offset.iso\n100000\n'` was expected. The doubled line end suggests a `\r\n` reaching the case's filter in some runs. Find where it comes from (curl's trace, the filter, the shell) and make the case hold every time, without hiding a real difference. Read the failing jobs' logs (`gh run view 48915186341 --log-failed`) for the whole output; a Windows lane cannot run Linux or macOS, so the next CI run is the proof.

If the difference is a Curl fault rather than the platform or the recipe, write it in `Factory/Decisions-Inbox.md` for the planner to file. Change only what is needed; keep the recipe's task, title and other cases.
## Acceptance
- [ ] The claims hold on Linux, macOS and Windows in every run, by the CI logs, with any platform difference named in the case id and the prose
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48915186341 (branch `verify-run/curl-preview-19`).
