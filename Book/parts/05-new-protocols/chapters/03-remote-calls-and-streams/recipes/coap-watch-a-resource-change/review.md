<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: coap-watch-a-resource-change

Verdict: accept with fixes

Checked against Book/REVIEW.md, `recipe.yml`, `recipe.adoc`, `verified.yml`, the pinned `.rel/p23` programs (surl 0.1.16, Curl 0.4.0-preview.8, curl 8.22.0) and their sources (Surl ADR-0097 and `CoapFlowObservers.cs`, Curl ADR-1064) on 2026-12-05, Windows only: lint 0 findings; verify 8 of 8 cases before the fixes and 9 of 9 after them.

## Findings

1. Fixed, and a case added. The Discussion did not say that `surl` sends a notification when Max-Age lapses even if the file has not changed (ADR-0097, decision 5). A gateway that reacts to every notification would react every 60 seconds with nothing changed. Added the case `unchanged-sent-again` at the end of `recipe.yml`, added `28` to `exit-codes`, and added the sentences that say it and tell the gateway to compare representations. No existing case was changed.
2. Fixed. "Either way the file stays as it was and the gateway is sent nothing" had no case: the `locked` and `readonly` servers serve no `site` folder and have no observer. Removed the sentence.
3. Fixed. The Discussion did not say why writes are refused by default. Added one sentence: with both options, anyone who can reach the port can replace or delete the files.
4. Fixed. The `DELETE` paragraph stated that the last notification is `4.04`, but `delete-ends` shows only an empty payload. The code is now given as RFC 7641's error response, with the citation, not as something the test showed.
5. Fixed. Spelled out POSIX (Portable Operating System Interface), URL (Uniform Resource Locator) and RFC (Request for Comments) on first use.
6. Left for the author: the claim of the case `no-anonymous` ends "so nothing changes for an observer", which the case does not test; it checks only the `4.01`. A reviewer may not change an existing case. Cutting that clause would settle it.
