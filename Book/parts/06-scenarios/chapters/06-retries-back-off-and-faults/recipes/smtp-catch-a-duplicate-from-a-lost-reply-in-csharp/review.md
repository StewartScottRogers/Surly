<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-catch-a-duplicate-from-a-lost-reply-in-csharp
Verdict: accept with fixes
Checked against the pinned releases in `.rel/p23` (`Surly.Surl.Api` 0.1.16, `Surly.Curl.Api` 0.4.0-preview.8) on windows, 2026-12-05: `recipe.yml`, `recipe.adoc`, `lost-reply.cs`, `verified.yml`; `verify.py` verified in three runs in a row before the fixes and once after; `lint.py` 0 findings and `build.py` succeeded after the fixes; a byte dump of both exchanges from a temporary copy of the program.

## Findings

All were minor. 1 to 5 are fixed in `recipe.adoc`; no case was added or changed.

1. Refusals (rubric 7): the 320-byte cut depends on a CRAM-MD5 login, and the recipe did not say why that is the mechanism. Added that `surl` does not offer `PLAIN` or `LOGIN` over unencrypted `smtp://` by default, why, and that `AllowPlaintextAuthentication = true` would offer them and could change the count. The dump shows `250 AUTH CRAM-MD5` as the only mechanisms line; the property exists on `SurlServerOptions`. No case runs with it set.
2. Truth (rubric 5): "Only a reply lost after the message makes the duplicate, and only a count by `Message-ID` ... finds it" claimed more than two cut positions and one way of counting show. Narrowed to the two cuts, and to the count showing what the sender's `250` does not.
3. Truth: with `AfterBytes = 319`, "before the server has the message" is now "before the server has taken the message", matching the `cut-before` claim.
4. Options (rubric 6): the path `shop.example.com` and `HttpMethod.Put` were not explained for SMTP. Added that `Put` uploads the body and the path is the name sent in `EHLO` (seen in the dump).
5. Acronyms (rubric 9): spelled out URL and CRAM-MD5. The greeting-to-`354` list now says the record shows the total, since the program prints only the total and not each reply.

## Notes, no change made

- The `solution` claim says "one byte into the reply" and leaves the number 320 to the program; `cut-before` names 319. A port would get 320 from those two together.
- Verified on windows only.
