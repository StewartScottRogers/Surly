<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-fail-one-command-in-csharp
Verdict: accept with fixes

Checked against REVIEW.md, recipe.yml, recipe.adoc, fail-a-fetch.cs and verified.yml, with `verify.py` run on 2026-12-04 on windows using the `.rel/p23` pins (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, .NET 11.0.100): 11 of 11 cases pass after the fixes, and `lint.py` reports 0 findings.

## Findings
1. Added a missing case, `missing-message`, with a `missing` mode in fail-a-fetch.cs (and its line in the header comment). The Discussion claimed a missing message gives the same code 78 as the refused fetch, and no case showed it. It passes: same code and same message. The existing cases are unchanged.
2. Fixed: the Discussion said the response code in "the server's text" tells the two failures apart. The `CurlException` message does not carry the server's text. It now says the exception does not tell them apart and that the response code is in the server's reply, shown by the recorded exchange.
3. Fixed: "a client keeps its IMAP session with the folder selected, which is right for an app" had no case. Replaced with the reason this program uses one `CurlClient` per read.
4. Fixed: "A `NO` refuses one command; the session and the login stay" had no case, since every read uses a new client. Now says only that the rule refuses one command and leaves the others alone (`search-unaffected`).
5. Fixed: "`server.Mail.DeliverAsync`, which is synchronous" contradicted the method's name and the `await`. Now says the message is delivered when the awaited call returns.
6. Fixed: spelled out Uniform Resource Locator (URL) and Simple Mail Transfer Protocol (SMTP) on first use.
7. Fixed: a missing space in fail-a-fetch.cs (`string sent =string.Concat`).
8. Noted, not changed: the `select-fails` claim says the refusal comes "before any search is sent", but the case asserts only the exception and the next search. The Discussion does not repeat the phrase.
