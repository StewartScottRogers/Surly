<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: coaps-serve-over-dtls-in-csharp
Verdict: accept with fixes
Checked against REVIEW.md items 1 to 14, `recipe.yml`, `recipe.adoc`, `serve-over-dtls.cs` and `verified.yml` (verified 2026-12-11 on windows with Surly.Surl.Api 0.1.18, Surly.Curl.Api 0.4.0-preview.19, dotnet 11.0.101: 9 of 9 cases pass). I did not re-run `verify.py`; lint reports nothing for this recipe after the fixes.

## Findings

1. Item 14 (fixed): every Discussion paragraph but one ran past 60 words, some past 130. I split them, one idea each, with no change of meaning. The case list and the code are untouched.
2. Item 5 (fixed): "the response code is always the first entry of `Headers`" had no case behind "always". The cases show it for `2.05` and `4.01` only. It now reads "In the cases here ...".
3. Item 4 (fixed): "Plain CoAP has no way to carry a login" was stated as a fact about the protocol. The case `password-not-sent` proves only that the password changes nothing in `Curl.Api`. The sentence now says that the read is still `4.01`, so the login is not sent.
4. Item 5 (fixed): "It is for a test, never for a server sensors reach" is advice, not a tested claim. It is now "Use it in a test, not on a server that sensors reach."
5. Item 13 (fixed): the Discussion did not say when not to use this recipe. I added a closing paragraph that sends a reader who wants a shell to `<<coaps-serve-over-dtls>>` and one who wants an agent to `<<coaps-serve-over-dtls-from-an-agent>>`. Both targets exist and lint resolves them.
6. Item 4 (left, for the author): "`Curl.Api` offers certificates, not pre-shared keys" is a restatement of the cases `account-refuses-coaps-too` and `account-alone-is-a-psk`, not a case of its own. It is supported by them but not proved on its own. A case that gave `Curl.Api` a pre-shared key, if the API ever allows one, would settle it. Not blocking.
7. Item 6 (left): `SurlServer.BoundUrl` is used in the code but not named in the Discussion. It is a property of the server, not an option, so I left it.
8. Items 1, 2, 3, 8 to 12: pass. The Problem is the reader's, the Solution covers it with the one program, every acronym (CoAP, DTLS, TLS, UDP, HTTP) is spelled out on first use in the prose, the voice is dry with no exclamation marks, "simply" or "just", and every case id and claim is specific enough to port.
9. Item 7: pass. The refusals (untrusted certificate, plain to the DTLS port, account closing plain CoAP, no certificate and no account) each say what refuses and what loosens it (`AllowAnonymous`, a certificate, `--self-signed`, `--user`).
10. The earlier `review.md` was written against 2026-11-22 builds that are no longer the pins. It is replaced.
