<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-build-urls-with-the-libcurl-url-api

Verdict: accept with fixes

Checked against REVIEW.md, recipe.yml, recipe.adoc, urls.cs and verified.yml, with `verify.py` re-run after the fixes on windows with the pins in `.rel/p23` (surl 0.1.16, Surly.Libcurl 0.4.0-preview.8, dotnet 11.0.100): 12 of 12 cases pass. `lint.py` reports 0 findings and `build.py` builds the book.

## Findings

1. Fixed, and a case added: the Discussion said a query "keeps its first `=`", but no case had a second one. Added case `query-second-equals` (`sum=a=b` is sent as `sum=a%3Db`), and the Discussion now says a later `=` is encoded as `%3D`. No existing case was changed.
2. Fixed: the Discussion credited <<rfc3986>> with keeping an explicit `:80`. The RFC citation now covers the lower-case scheme and the dot segments; the kept port is stated on its own.
3. Fixed: "so nothing is parsed twice" had no case. It now says the easy handle takes the parsed URL in place of a string.
4. Fixed: `CURLU_GUESS_SCHEME` is not exercised by any case or by the program. The sentence now cites <<libcurl-api>> and says the program does not pass it.
5. Fixed: the exit codes were not explained. Added one sentence on exit 1 for a refusal by `curl_url_set` and 0 for success.
6. Fixed: URL, API and RFC are now spelled out in the Problem, Solution and Discussion, and the Problem names libcurl.
7. Left for the author: the claim of case `parse-normalises` still ends "as RFC 3986 says" after listing the kept port. RFC 3986 section 6.2.3 treats removing a default port as a normalisation, so the claim should attribute only the scheme and the dot segments to it. A reviewer may not change an existing case.
8. Noted, no change: the C listing shows `parse` and `join` in full and `build` as a comment; the C# program has all three.
9. Noted, no change: `build` in urls.cs checks the result of setting the port only, not of setting the scheme, host, path or query. No case depends on those checks.
