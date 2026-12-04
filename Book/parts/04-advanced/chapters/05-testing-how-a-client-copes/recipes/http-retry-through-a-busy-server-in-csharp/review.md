<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-retry-through-a-busy-server-in-csharp
Verdict: accept with fixes
Checked against REVIEW.md, recipe.yml, recipe.adoc, busy.cs and verified.yml, and the pinned releases in .rel/p23 (Surl v0.1.16, Curl v0.4.0-preview.8, Surl.Api 0.1.16, Curl.Api 0.4.0-preview.8): verify.py passed on windows before and after the fixes.

## Findings

All were fixed by the reviewer. No case was changed or added.

1. Discussion: `surl --fault error;reply=503` is not a command that works; the pinned `surl` refuses it, exit 2, "kind error needs key scheme or key listener". Fixed: `surl --fault "error;scheme=http;reply=503"`.
2. The list of statuses `curl --retry` counts as transient left out `522` and `524`, which the pinned `curl --manual` and the Curl source include. Fixed in the Discussion and in the `transient` array of `busy.cs`. No case answers with either status.
3. Claims with no case: that an error reply must fit its protocol's shape, and that a process's first `Curl.Api` request is slower than the rest. Fixed: the first now says only that `503` is an HTTP reply; the second is now the reason for the warm-up request, with no comparison.
4. Wording that went past the test: `RecordExchanges` keeping "every" event, and the waits being "well under twenty" on a slow machine. Fixed: "a record of its events", and twenty as the upper end that leaves room.
5. `ListenUrls`, port `0`, `BoundUrl` and `Files` were used but not explained. Fixed: two sentences added.
6. "Two requests for the file" in the `/health.txt` sentence could be read as `/report.txt`. Fixed: it names `/health.txt`.
