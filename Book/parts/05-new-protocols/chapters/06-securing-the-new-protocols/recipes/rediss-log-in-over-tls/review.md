<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: rediss-log-in-over-tls

Verdict: accept with fixes

Checked against REVIEW.md, recipe.yml, recipe.adoc, verified.yml, hand runs of the refusal cases, `surl --help --allow-plaintext-auth`, and `verify.py` with the .rel/p23 pins (Surl 0.1.16, Curl 0.4.0-preview.8): 11 of 11 cases pass on windows; lint 0 findings.

## Findings

1. Fixed, Truth (5): "A Redis client logs in with its first command, `HELLO`" spoke for every client. It now says `curl` does.
2. Fixed, Reader (9): URL (Uniform Resource Locator) is spelled out on first use.
3. Fixed, Truth (6): the Solution uses `-s` without `-S`; the Discussion now says the refusal checks add `-S`.
4. Fixed, Truth (5): "a client cannot learn which user names exist" claimed more than the test shows (timing was not measured). It now speaks of the error text only.
5. Fixed, wording: "The refusals" is now "The two kinds of refusal", and "the first word of the message" is now the word `WRONGPASS` or `NOAUTH`, since the line begins with `curl`'s own text.
6. Added case `wrong-password-full-error`, Truth (4): the `Redis server answered HELLO with error:` prefix had no case.
7. Added case `unknown-user-full-error`, Truth (4): "the same answer for both" was only checked as far as the word `WRONGPASS`.
8. Added case `plain-wrong-password-same`: a wrong password over `redis://` gets the full `WRONGPASS` line. That the right password is not checked there rests on this, on `plain-refuses-the-password` and on `surl --help --allow-plaintext-auth` ("refuses unchecked by default").
9. Added server `anonymous`, case `anonymous-option-loosens`, `--allow-anonymous` in `surl-options`, and two sentences of Discussion, Truth (7): the `NOAUTH` refusal did not name its default or the option that loosens it.
10. No existing case was changed.
11. Not covered: Linux and macOS were not run. That `curl` never sends the login without `--cacert` is inferred from the handshake failing (exit 60; `curl -v` stops at the untrusted root); no server-log assertion checks it.
