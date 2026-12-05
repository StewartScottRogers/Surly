<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: coap-watch-a-resource-change

Verdict: accept with fixes

Checked against Book/REVIEW.md, `recipe.yml`, `recipe.adoc`, `verified.yml`, the pinned `.rel/p23` programs (surl 0.1.16, Curl 0.4.0-preview.8) and their decision records (Surl ADR-0097, Curl ADR-1064) on 2026-12-05, Windows only: lint 0 findings; verify passed all 9 cases, before and after the fix; `build.py --only` rendered the page.

## Findings

1. Fixed. The Discussion said "A file replaced another way is not notified at once", but the only other way a case tries is an HTTP `PUT` (`http-not-at-once`). It now says "A file replaced over HTTP is not notified at once". No case was added or changed.
2. Left for the author: the claim of the case `no-anonymous` ends "so nothing changes for an observer", and the build prints that claim in the book. The case checks only the `4.01`; it has no observer and does not read the file back. A reviewer may not change an existing case. Cutting that clause would settle it.
3. Left for the author: the title, "Watching a CoAP Resource Change", leaves a protocol acronym unexpanded, against the default in `Factory/Policy/Defaults.md`. The Problem spells it out, the sibling recipes' titles use "CoAP" too, and a reader would search for it, so it was not changed.
