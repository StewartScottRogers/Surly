<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: stomps-log-in-over-tls
Verdict: accept with fixes
Checked against `Book/REVIEW.md`, recipe.yml, recipe.adoc, verified.yml and `verify.py stomps-log-in-over-tls` on 2026-12-05 with the pins in `.rel/p26` (Surl v0.1.16, Curl v0.4.0-preview.11, win-x64): 7 of 7 cases pass on windows. `lint.py` after the fixes: 0 findings.

## Findings

1. Fitness (1, 2), fixed: the Problem asked for "a wrong password told from no password at all", but the `wrong-password` and `no-login` cases and the Discussion show the two cannot be told apart. It now asks for "a refusal that does not say whether the password was wrong or missing".
2. Truth (5, 7), fixed: the Discussion did not say that surl's refusal over `stomp://` comes too late to keep the password private. Added that the password has crossed the network by then, and that `stomps://` is what protects it. No case asserts this. Checked by hand with a bare listener in place of surl: curl's first packet was `CONNECT` with `login:alice` and `passcode:s3cret` in clear.
3. Reader (9), fixed: "URL" is now spelled out as Uniform Resource Locator on first use in the prose.
4. Reader (6, 10), fixed: the Discussion said `-S` still prints an error as though the Solution used it. It now says the refusals in the claims table add `-S`, and explains their `-m 5`.
5. Truth (5), fixed: "Every refusal is the same: curl exits 67" also seemed to cover the certificate failure, which exits 60. It now says "Each refused login above".
6. Voice (10), fixed: in the TLS sentence, "which is already negotiated" referred to "the first byte". It now names TLS.
7. Method (`Book/AI.md`), fixed: the Solution's three sentences of lead-in are now one.
8. Machine (12), not changed: `untrusted-certificate` claims curl never sends the login, but the case asserts only exit 60 and empty output. Checked by hand: `--trace-ascii` shows the certificate rejected with no data sent, and surl logs a failed TLS handshake.

No case was added or changed.

## Left for others

- `stomps-log-in-over-tls-in-csharp` and `stomps-log-in-over-tls-from-an-agent` carry the same Problem wording as finding 1. This review did not edit them.
- `.generated/` was not rebuilt (`build.py` was not run). `verify.py` rewrote `verified.yml`, which now reports curl 8.23.0; the generated blocks read before that run said 8.22.0.
- Linux and macOS were not run.
