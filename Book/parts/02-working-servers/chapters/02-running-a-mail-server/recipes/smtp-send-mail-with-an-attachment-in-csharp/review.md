<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-send-mail-with-an-attachment-in-csharp
Verdict: accept with fixes
Checked against Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 (pins in `.rel/p23`), dotnet 11.0.100, on windows, 2026-12-03, with `Book/REVIEW.md`: after the fixes below `lint.py` reports 0 findings, `verify.py` passes 9 of 9 cases and `build.py --only` renders the page.

## Findings

1. Fixed (rubric 3 and 7): the Discussion did not say why the program logs in, or that the server refuses a send without a login. Added a paragraph: `530`, `SendError` 55, why that is the default, and `AllowAnonymous` as the loosening property. `AllowAnonymous` itself has no case here; it rests on the cited `surl` README (`surl-readme`).
2. Added a missing case, `no-login`: without `CurlAuthenticationOptions`, `MAIL FROM` is answered `530` and the send fails with `CurlException` code 55.
3. Fixed (rubric 4 and 5): the Discussion listed the message's own header as the three request headers and two from `curl`. The stored message also begins with `Return-Path` and `Received`, which the `top` mode filters out. The Discussion now says so.
4. Added a missing case, `server-headers`: the names of all the header fields, in order.
5. Added a missing case, `as-is-body`: the case `bytes-as-they-are` claims the bytes are sent as they are, but its output shows only the part headers. The new case compares part 2's stored body with the 69-byte report.
6. Changed `send-report.cs` for the three new cases: modes `as-is-body`, `header-names` and `no-login`, their lines in the opening comment, a null `Authentication` in `no-login`, and the exception's message printed in that mode. The six earlier cases are unchanged and still pass.
7. Fixed (rubric 9): spelled out Uniform Resource Locator (URL) on first use.
8. Fixed (rubric 4): removed "and no flag set" after `ReadMessageAsync`; no case reads the flags.
9. Left as is: the claim of the case `top-headers` says the request's headers are "at the top of the message". They are at the top of the message `curl` wrote, below the two lines the server added. The case was not changed; `server-headers` states the full order.
