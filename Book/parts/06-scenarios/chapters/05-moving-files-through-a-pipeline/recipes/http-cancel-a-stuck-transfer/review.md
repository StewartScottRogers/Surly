<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-cancel-a-stuck-transfer

Verdict: accept with fixes

Checked against REVIEW.md with Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, dotnet 11.0.100, pins `.rel/p23`, 2026-12-05, windows: after the fixes, lint reports 0 findings, 4 of 4 cases pass and the book builds. Linux and macOS were not run here.

## Findings

1. Fixed (missing case added): the Problem asks for the connection freed, and the Discussion said the server frees it and that a `503` should be retried, but no case proved either. `server-still-holds-it` passes whether or not the place ever comes free. Added case `freed-after-cancel` and a `freed` run in `cancel.cs`: one connection per address, send every half second until `200`, within 30 s. The three earlier cases are unchanged and still pass. The new case has run on Windows only.
2. Fixed: the Discussion states the result of the new case in one added sentence.
3. Fixed: the program's exit codes were not explained in the Discussion. Added a short paragraph.
4. Fixed: "The aborted connection is closed" said more than the record check shows, which is that it is not reused. Removed "is closed".
5. Fixed: "takes a few seconds" for the first request has no case. Now "can take seconds".
6. Noted, no change: "1 on Windows and 0 on Linux" for `NumConnects` rests on an earlier continuous integration run (Linux, run 45018591547, in the previous review), not on a case. The cases accept either value.
7. Noted, no change: a temporary copy of the program that printed `server.Exchanges` showed the abandoned connection's record present, with its request, when the reuse check runs. The `next on the given-up connection: no` line is therefore not passing on an empty record.
