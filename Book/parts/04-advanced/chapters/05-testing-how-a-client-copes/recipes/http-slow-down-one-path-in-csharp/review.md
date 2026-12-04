<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-slow-down-one-path-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, slow-path.cs and verified.yml, and a fresh verify.py run on 2026-12-04 with the .rel/p23 pins (dotnet 11.0.100, Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8): 4 of 4 cases pass on windows (one run); lint.py reports 0 findings.

## Findings
1. Fixed, case added (`slow-itself`): the `segment-prefix` claim said `/slow` matches `/slow` itself, and the Discussion said that without `Times` the rule holds every matching request, but no case tested either. The new case fetches `/slow` and `/slow/report.txt` at once under the two-second limit; both fail with CurlException 28, in either order. The three earlier cases are unchanged.
2. Fixed: the Discussion now says that `/slow` itself is held, and what the program prints with `/slow` as its second argument.
3. Fixed (rubric 6): `ListenUrls` with port `0`, `BoundUrl` and `Files` were used but not explained; two sentences added.
4. Fixed (rubric 5): "the slow one never holds up the fast one" is now "here the slow one does not hold up the fast one"; "so a slow machine does not break the check" is now "so that a slow machine is unlikely to break the check".
