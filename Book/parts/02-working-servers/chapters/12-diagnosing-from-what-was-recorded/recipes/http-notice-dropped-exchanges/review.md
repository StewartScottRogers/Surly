<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-notice-dropped-exchanges
Verdict: accept with fixes
Checked against REVIEW.md, recipe.yml, recipe.adoc, dropped.cs and the XML documentation and source notes of Surl v0.1.16 in the p23 pins; after the fixes, `verify.py` passes 5 of 5 cases on windows (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, dotnet 11.0.100, 2026-12-04), `lint.py` reports 0 findings and `build.py` completes.

## Findings
1. Fixed, case added: the Discussion said a client that keeps its connection open would put many requests in one exchange, and no case showed it. I added the case `kept-open` to recipe.yml and a mode of that name to dropped.cs, which leaves out `Connection: close` and skips the catch-up wait. In a run of it, 1,202 requests left 9 exchanges, none dropped; the case allows any count of one or two digits. The four earlier cases are unchanged.
2. Fixed, program: if the ten-second wait ran out, or the record held fewer exchanges for any other reason with none dropped, the program could report `FAIL: nothing was dropped, so the app never opened its session`. It now checks that the record holds as many exchanges as requests made, and otherwise reports `INCONCLUSIVE`, exit 2. No case reaches this branch, because none can force the record to fall short while requests close their connections.
3. Fixed, prose: added one sentence to the Discussion describing the check in finding 2.
4. Fixed, prose: the Discussion said each exchange's bytes stay in memory for the life of the server, which is not true of a dropped exchange. It now speaks of the exchanges the record keeps.
5. Fixed, prose: spelled out Uniform Resource Locator (URL) on first use.
6. Not changed, for the author: the Discussion cites `surl-readme` for the record's properties and bounds, but a search of the README in the pinned Surl source found no mention of `MaxRecorded...` or of one exchange per connection. The bounds and their defaults are stated in the XML documentation of `Surl.Api`. The verdict does not depend on it.
