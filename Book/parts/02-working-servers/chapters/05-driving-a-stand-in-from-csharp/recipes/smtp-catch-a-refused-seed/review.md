<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-catch-a-refused-seed

Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `catch-seed.cs`, the Surl.Api 0.1.16 XML documentation and `surl --help all` from `.rel/p23` (Surl v0.1.16, Curl v0.4.0-preview.8). `verify.py smtp-catch-a-refused-seed` reported `verified` on windows before the fixes and again after them; `lint.py` reported 0 findings before the fixes and 0 after them. No case was added or changed.

## Findings

All fixed by this review.

1. Problem: "one address has a typo the server does not know" said the server did not know the typo. Now "one address has a typo, so the server does not know it".
2. Discussion: URL was not spelled out on first use. Now Uniform Resource Locator (URL).
3. Discussion: the `shop.example.com` path on the request URL and the request's `Body` were not explained (rubric 6). Added both.
4. Discussion: `surl`'s reason for accepting unknown addresses was cited to RFC 5321, which does not describe `surl`. Now cited to `surl-readme`; `rfc5321` moved to the first mention of SMTP.
5. Discussion: "The other refusals have their own words" implied there are only two others; the API documentation also lists `StoreFull` and the like. Now "Two other mistakes in an address".
6. Discussion: the SMTP reply `550 5.7.1 Relaying denied` had no case here (rubric 4), and the refusal had no reason given (rubric 7). Replaced the reply text with the reason and a pointer to `smtp-serve-a-mail-domain`.
7. `recipe.yml`: `api-types` omitted `SurlEventKind` and `StoreKind`, both used by the program. Added, and named both in the Discussion's witness sentence, as `lint.py` requires.
