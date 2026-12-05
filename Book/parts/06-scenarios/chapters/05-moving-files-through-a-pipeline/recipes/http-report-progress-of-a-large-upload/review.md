<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-report-progress-of-a-large-upload

Verdict: accept with fixes

Checked against REVIEW.md, recipe.yml, recipe.adoc, progress.cs, verified.yml and the Curl.Api XML documentation, with Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 (.rel/p23), 2026-12-05, windows: `verify.py` reports verified, 2 of 2 cases pass. The refused case run five more times by hand gave 4 reports and the same output each time.

## Findings

1. Fixed: the Discussion said a progress bar never reaches the end after a refusal, but the last report is 0 of 0, which a bar comparing sent with total would read as finished. It now says a total of 0 means the size is not known (Curl.Api's documentation of `CurlTransferProgress`) and must not be read as done.
2. Fixed: the program's exit codes were not explained. The Discussion now gives them (0 for 201 or 204, 1 otherwise). The cases show 201 giving 0 and 405 giving 1; the 204 branch is read from progress.cs and has no case.
3. Fixed: the refusal had no reason for being the default. Added that `surl` lets nobody write to what it serves until told to.
4. Fixed: HTTP, MiB and SHA-256 were not spelled out on first use; the Problem now names HTTP, so the index shows the protocol.
5. Fixed: removed the unmeasured "takes a few seconds" about the first request; the sentence now says why the warm-up is there. The comment in progress.cs still says "a few seconds" and was left alone.
6. Not changed: "A `Report` that throws aborts the transfer" and the remark about `Progress<T>` have no case. The first is stated in Curl.Api's documentation of `CurlRequest.Progress` and is cited; the second is .NET behaviour, worded as "could". A throwing-`Report` case would be worth adding in a later revision.
7. Not changed: the refused case matches `reports: \d+`, but progress.cs prints `10 or more` from ten reports up, so a refusal that produced ten or more would fail the match. The five runs by hand each made 4, and both verify runs passed. If it ever flakes, print the number for the refused case.

No case was added or changed.
