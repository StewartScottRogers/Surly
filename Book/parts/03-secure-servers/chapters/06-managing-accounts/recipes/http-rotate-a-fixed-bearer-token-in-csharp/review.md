<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-rotate-a-fixed-bearer-token-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md, the Surl v0.1.16 source and Surl.Api README in the p23 pins, and `verify.py` with Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 on windows (2026-12-04): 7 of 7 cases pass after the fixes; `lint.py` has 0 findings.

## Findings
1. Fixed, false claim (rubric 4 and 5): the Discussion said "No event and no log line holds a token". With `RecordExchanges` on, as in this program, the recorded exchanges keep the real `Authorization: Bearer` header; the Surl documentation says so, and a probe over HTTP/1.1 showed it. The sentence now covers only the `LoginJudged` events and the log at `LogLevel.Info`, and warns about `server.Exchanges`.
2. Added a missing case, `recorded-exchanges-keep-token`, for finding 1. It forces HTTP/1.1 because HTTP/2 header compression hides the token from a text search.
3. Fixed (rubric 7): the Discussion did not say why a server with its last account removed stays closed, or which option loosens that. It now does, and names `ResetAsync` as the way a test reopens this server. Added two missing cases, `reset-reopens` and `allow-anonymous-accepts-any`.
4. Changed `rotate-token.cs` for the added cases: modes `recorded`, `reopen` and `anonymous`, the `AllowAnonymous` property (true only in `anonymous`), one `using`, the HTTP/1.1 setting (only in `recorded`) and the header comment. Added `SurlExchangeRecord`, `CurlHttpOptions` and `HttpVersion` to `api-types`. The four earlier cases are unchanged and pass.
5. Fixed (rubric 9): "API" in the Problem is now spelled out.
6. Fixed (rubric 5): "every client holding the old token fails from that moment" is now "a client still sending the old token is refused from its next request". The test uses a fresh client for each request.
7. Fixed: "The refusals are exceptions" was wrong for `Remove`, which returns `false`. The paragraph now says why each call is refused and that the runs exit `0`.
