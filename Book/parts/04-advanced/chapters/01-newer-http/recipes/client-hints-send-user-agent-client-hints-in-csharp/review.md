<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: client-hints-send-user-agent-client-hints-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs and verified.yml (verified, both cases pass, Windows only, Surl.Api 0.1.18, Curl.Api 0.4.0-preview.19). I did not re-run verify.py.

1. Fitness (1 to 3): the Solution does what the Problem asks, with the simplest option the two libraries offer. No finding.
2. Truth (4, 5): the Discussion said that a misspelled extension option fails with exit code 2. No case covers it and `exit-codes` is `[0]`. Fixed: sentence removed.
3. Truth (4, 5): the Discussion said `curl` sends the hints "to `https` URLs and to loopback" and that plain `http` is "where `curl` sends the hints without TLS". Only loopback over `http` was tested. Fixed: it now says the first case shows the hints arriving over `http` on `127.0.0.1` and that `https` was not tried. A port that wants the `https` claim needs a case.
4. Reader (9): "TLS" appeared without being spelled out; the fix in finding 3 removed it. No other unexpanded acronym remains (`Sec-CH-UA` is a header name).
5. Reader (10): "`CurlClient.Create()` is enough to read it" was wrong; the client sends. Fixed to "send".
6. Length (14): three Discussion paragraphs ran past 60 words. Fixed by splitting the extension-option paragraph, the `RecordExchanges` paragraph and the https/http paragraph. The hints paragraph is about 60 words and stays.
7. Left as is (4): "`Surl.Api` has no server that answers by the hints" is a statement of absence with no case. It is a scope note, not a behavior claim, and it is the reason for the next sentence; the author may drop it.
8. When not to use (13): the last paragraph names the console and agent recipes and links them. No finding.
9. Machine (11, 12): the Problem is specific enough to select from the index; the solution case's regex fixes the order and shape of the three hints. No finding.

Cases were not changed and none were added.
