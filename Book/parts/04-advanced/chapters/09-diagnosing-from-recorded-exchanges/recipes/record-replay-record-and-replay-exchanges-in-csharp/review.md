<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: record-replay-record-and-replay-exchanges-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs and verified.yml (status verified, all 7 cases pass on Windows only, Surl.Api 0.1.18, Curl.Api 0.4.0-preview.19); I did not re-run verify.py. The three See Also recipes and the bibliography keys exist.

Findings (minor, fixed by the reviewer; no case changed):

1. Item 4: the Discussion said the file name was "the SHA-256 digest of the method and the URL". No case proves how the name is derived, only that it is 64 hexadecimal digits. Reworded to match the case.
2. Item 4/5: "replay serves the same bytes every time" had no case ("every"). Reworded to "replay answers from the folder, not from a server", which the replay cases show.
3. Item 6: `SurlServerOptions.RecordExchanges = true` is used in program.cs (it makes `Exchanges.Count` meaningful) but was not in the Discussion. Added one sentence saying what it does here.
4. Item 14: the paragraph on `surl.test` and `ConnectTo` ran to about 70 words. Split into two. Also dropped the unproved remark that the key is "the URL, not the port" from it; the not-recorded and method-in-key cases support the method-and-URL key in the later paragraph.

Left as is:

5. Item 13 is met (live behaviour and HAR named, linked). Item 12: case ids and claims are specific enough to port.
6. Platform note: verified on Windows only so far; Linux and macOS results are still to come (not a prose matter).
