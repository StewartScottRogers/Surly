<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-download-many-files-in-parallel-from-an-agent

Verdict: accept with fixes

Checked against REVIEW.md and the `.rel/p26` pins (surl and surl-mcp 0.1.16; curl and curl-mcp from Curl v0.4.0-preview.11), Windows x64, 2026-12-05: after the fixes below, lint reports 0 findings and 6 of 6 cases pass in `verify.py`. `parallel.cs` was also run repeatedly in temporary folders: `capped` 12 times, `uncapped` 4, `no-fail` 3, plus 25 runs of a copy of `capped` that also summed `%{num_connects}`.

## Findings

1. Truth, rubric 5, fixed: the Discussion said an agent reading only `exitCode` "would report success with files missing". Without `-f` no file is missing. In one probe all fifty were on disk, 19 whole and 31 holding the 24-byte text `503 Service Unavailable`.
2. Truth, rubric 4, fixed: "a name the tool checks against its root before `curl` runs" had no case. Removed.
3. Truth, rubric 5, fixed: fifty `transfer` calls were said to run "one after another". An agent decides that, and no case shows it. Removed the phrase.
4. Refusal, rubric 7, fixed: the Discussion did not say why the limit refuses or which option would loosen it.
5. Reader, rubric 9, fixed: URL was not spelled out.
6. Left as is: `--parallel-max 4` equals the server's limit. The console twin reports one macOS run, with a limit of 8, in which an equal cap met a `503`. Here, on Windows, all 12 plain `capped` runs ended 50 of 50, and all 25 probe runs did so over exactly 4 connections in total, so `curl` reused them and opened none that could race the limit. Linux and macOS are not covered by this review.
7. Left for the author or mechanic: `verify.py` ran `curl-mcp` from preview.11, but `build/packages.yml` and this recipe's `mcp.json` name `Surly.Curl.Mcp@0.4.0-preview.8`, and `verified.yml` records only `0.4.0.0`, which does not tell the two apart. The preview.8 host a reader would start from `mcp.json` was not run here.
8. Fitness and machine: otherwise sound. The Problem is decidable from the index, the cap answers it, and `--retry` is marked as the cure for an unknown limit.

## Fixes made by this review

* Added a case, `refused-leave-files` (it was missing): without `-f`, all fifty `out-no-fail/f<n>.txt` files exist although the program exits 1 because fewer than fifty are whole. No existing case was changed.
* Discussion: replaced "files missing" with the fact that all fifty files are on disk and some are not the file served.
* Discussion: removed the root-check clause and "one after another".
* Discussion: added why the limit refuses and that a larger `--max-connections-per-address` would let more in; reworded the sentence about an agent not being able to see the limit.
* Discussion: spelled out URL.
* Re-ran `verify.py` and `build.py --only`, which rewrote `verified.yml` and the generated files.
