<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-give-a-group-write-access

Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `verified.yml`, the generated Solution and claims blocks, `surl --help` for `--allow-anonymous`, `--share` and `--share-access`, and hand probes; after the fixes, lint reports 0 findings, `verify.py` passes 20 of 20 cases on windows with surl 0.1.16 and curl 8.22.0 (2026-12-03), and `build.py` completes.

## Findings

All fixed by the reviewer. None of the 15 original cases was changed.

1. Rubric 4: "`--allow-uploads` is still needed for the editors" and "a `readonly` share refuses every write whatever the grant says" had no case for an editor holding `rw`. Added cases `grant-needs-allow-uploads` (550, exit 25) and `readonly-beats-grant` (550, exit 25), with two servers, `no-uploads` and `frozen`, and one fixture, `spare/plan.txt`. `no-uploads` serves its own folder so that it does not collide with the lock `main` holds on `team`. The fixture also appears at the head of the Solution block and in `run.sh` and `run.ps1`. The readonly case proves refusal of an upload, not of every other kind of write; that wider statement rests on the cited `surl-readme`.
2. Rubric 4 and 5: "`--allow-anonymous` accepts every login without checking it" was tested only with Ed's correct password, which does not show that nothing is checked. Added case `anonymous-accepts-wrong-password` (exit 9, not 67).
3. Rubric 12: `outsider-root-listing` compares the joined output of two listings, so it would also pass if Gus saw `team` and Rita saw nothing. Added case `outsider-root-is-empty`.
4. Rubric 4: "the folder must exist, since `surl` creates none" had no case. Added case `share-folder-must-exist` (exit 37) and added 37 to `exit-codes`.
5. Rubric 1: the Problem said a caller with no account finds the share missing. On `main` that caller is refused at login (530); the share is missing only to a caller let in by `--allow-anonymous`. The Problem now says so.
6. `recipe.adoc`, Solution: the sentence about "the other two servers" now names all four.
7. Rubric 6: "In the checked claims, `-s` silences ..." now reads "In the commands", since the Solution command uses `-sS` too.
