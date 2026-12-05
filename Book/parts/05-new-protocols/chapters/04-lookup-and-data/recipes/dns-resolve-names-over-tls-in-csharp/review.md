<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dns-resolve-names-over-tls-in-csharp
Verdict: accept with fixes
Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `call-by-name.cs`, `verified.yml`, the XML documentation of Surly.Curl.Api 0.4.0-preview.8, and `lint.py`, `verify.py` and `build.py` on 2026-12-05 with the `.rel/p23` pins (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8) on windows: 4 of 4 cases pass.

## Findings
All fixed by the reviewer; none is left for the author.

1. Truth, rubric 4: "the DNS listener speaks DoT alone" had no case for "alone". A probe with a copy of the program, using `Transport = "tcp"` against this listener, failed with curl error 56 on windows. Removed "alone" from the Solution sentence and the Discussion. No case was added, since the code was checked on windows only. The comment in `call-by-name.cs` still says "alone".
2. Truth and Reader, rubric 3 and 8: the closing paragraph named "`curl`'s own DoT resolver" without saying it is the console program's. Reworded: it is `--dns-over-tls` on the console, and `CurlNetworkOptions` has `DohUrl` and no DoT resolver property, so the two requests here stand.
3. Truth: the DoT framing sentence had no citation. Cited `rfc7858` there and in See Also, and added it to `references` in `recipe.yml`.
4. Truth, rubric 5: "trusts exactly the certificate this server made" claimed more than the cases show. Removed "exactly".
5. The program's own exit codes, 0 and 1, were not explained. Added a short paragraph.

## Minor fixes made by the reviewer
- The fixes in findings 1 to 5.
- Title changed from "Resolving over DNS-over-TLS in C#" to "Resolving Names over DNS over TLS in C#", in `recipe.yml` and `recipe.adoc`, to match the console recipe and a search for the problem.
- Spelled out on first use: HTTP, URL, SOA, NS, JSON. Glossed `NXDOMAIN` as "no such name". Reworded the second sentence of the Problem.
- No case was added or changed. `call-by-name.cs` was not changed.
