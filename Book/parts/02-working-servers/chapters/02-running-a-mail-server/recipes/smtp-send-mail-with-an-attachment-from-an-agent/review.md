<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-send-mail-with-an-attachment-from-an-agent
Verdict: accept with fixes
Checked against REVIEW.md with the pinned releases of `.rel/p23` (Surl v0.1.16, d865bc0e1; Curl v0.4.0-preview.8, e3ec942795; surl-mcp 0.1.16, curl-mcp 0.4.0.0, ModelContextProtocol.Core 2.4.0): `lint.py` 0 findings, `verify.py` 7 of 7 cases pass on windows, 2026-12-03; page rebuilt with `build.py --only`.

## Findings

All fixed in this review. The five earlier cases are unchanged, and their program branches print what they printed before.

1. The Discussion said the stored message's header had the three `-H` lines and two that `curl` added. `surl` also stores `Return-Path` and `Received` above them; the `top` branch filtered both out. Fixed: the prose says so. **Added case** `trace-headers`, with a `trace` branch in `send-report.cs`. The claim of the existing case `top-headers`, "at the top of the stored message", should be read as the top of the header `curl` wrote; its wording is left as it was.
2. "A file that is not there stops `curl` before it sends anything" had no proof of "before it sends anything": `missing-file` checks the exit code and error line. **Added case** `missing-file-unsent`, with an `unsent` branch in `send-report.cs`: after exit 26, `get_exchanges` holds no exchange. One sentence added to the Discussion.
3. "`read_message` ... sets no flag" had no case here. Removed; it does not help with this Problem.
4. "answers Ann's delivery, or `{"timed_out":true}`" had no case here. Reworded to say only that the program waits at most ten seconds.
5. URL and JSON were not spelled out on first use in the prose. Fixed.
6. `recipe.yml` metadata: `get_exchanges` added to `mcp-tools` for the added case, and `26` added to `exit-codes`, which listed only `0`.
7. `send-report.cs`: the two new branches are listed in its header comment.
