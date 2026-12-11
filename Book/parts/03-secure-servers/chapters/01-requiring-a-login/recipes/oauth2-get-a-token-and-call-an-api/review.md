<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-get-a-token-and-call-an-api

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, reading `recipe.yml`, `recipe.adoc`, `verified.yml` and the generated solution block, with `lint.py` run and `verify.py oauth2-get-a-token-and-call-an-api` run on Windows after `source .rel/p33/env.sh` (surl 0.1.18, Curl 8.23.0): all 12 cases pass, status `verified`, run again after the fixes below.

1. Fixed (item 9): the Problem used "API" before it was spelled out. It now reads "application programming interface (API)", and the Discussion's first sentence no longer spells it out a second time.
2. Fixed (item 9): "HTTP" was never spelled out. The first use, in the paragraph on `--oauth2-client-id`, now reads "Hypertext Transfer Protocol (HTTP) Basic".
3. Fixed (item 14): seven Discussion paragraphs ran past 60 words (66, 78, 68, 83, 73, 94 and 70). Each is split at an idea boundary, with no words changed. The `openssl` sentence moved up to join the TLS sentence, so the `surl` option paragraph stays on `--directory` and `--user`. The longest paragraph is now 57 words.
4. Not changed (item 3): the Solution's `--oauth2-token-cache tokens` is there mostly to keep the test's cache out of the reader's per-user folder, because `curl` caches by default. The Discussion says what the default does and how to turn it off, and the `cache-file` case needs a known folder, so the option stays. A reader can leave it out.
5. Not changed (items 4 and 5): three claims have no case of their own. The 30-second expiry margin and "until it expires" rest on the citation <<curl-adr-1034>>, which item 5 accepts. "Before connecting" for the missing `--oauth2-client-id` and for `http://localhost` goes slightly further than the cases do: they prove exit `2` and the message, but not that no connection was tried. The wording is fair for a usage error, and I left it.
6. Not changed (item 8): `lint.py` reports that See Also points at two recipes not written yet, `oauth2-get-a-token-and-call-an-api-in-csharp` and `-from-an-agent`. The site shows them as planned, and the recipe reads alone without them.

Items 1, 2, 6, 7, 10, 11, 12 and 13 raised nothing:
- The Solution does exactly what the Problem asks.
- Every option used is explained as it works here.
- Both refusals (the wrong secret, exit `67`, and the `http://localhost` secret, exit `2`) say why they happen. The `401` from `other` is explained too.
- The "when not to use it" paragraph names the device flow, PKCE and `--oauth2-bearer`, with a link.
- The voice is dry, and there is no "simply", "just" or exclamation mark.
- The case ids and claims are specific enough to port from.

No case was added or changed.
