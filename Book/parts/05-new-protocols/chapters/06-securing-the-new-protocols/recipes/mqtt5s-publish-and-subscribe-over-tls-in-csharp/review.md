<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: mqtt5s-publish-and-subscribe-over-tls-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), Book/AI.md, recipe.yml, recipe.adoc, program.cs and verified.yml (status verified, all six cases pass on windows, Surl.Api 0.1.18, Curl.Api 0.4.0-preview.15). I did not re-run verify.py; the file is dated today and matches the cases.

Findings:

1. Fixed (minor, item 4). The Discussion said `--mqtt5-disconnect-after-retained` makes reading the response end by itself. No case isolates the flag (none runs without it). I reworded it to say the solution relies on it and what the solution shows. If you want the claim in full, add a case with the flag removed that expects a timeout; I did not add one.
2. Open, non-blocking (items 4, 5). "MQTT 5 wrapped in TLS from the first byte, as `https://` wraps HTTP" has no case. The `plain-client` case (code 56) is consistent with it but does not prove it. The citation of rfc8446 supports TLS, not the wrapping. Satisfied by softening to what the cases show, or by a citation to the Curl protocols page for `mqtt5s`.
3. Open, non-blocking (items 4, 5). The reason given for code 56 ("the broker answers a plain CONNECT with nothing the client can read") is a mechanism the case does not test. It is in the `plain-client` claim in recipe.yml, which I must not change. Satisfied by wording the claim as "throws code 56, RecvError" and dropping the mechanism.
4. Open, non-blocking (item 7). `AllowAnonymous` is explained as "no login is needed", but the Discussion does not say that refusing anonymous clients is the broker's default, or that this option loosens it. No case shows the refusal. Satisfied by a case with `AllowAnonymous` off that expects a refusal, then one sentence.
5. Open, non-blocking (item 5). "the payload of each message" implies several messages; every case reads one. Satisfied by "the payload of the message".
6. Checked, no finding: the Problem is the reader's, one sentence, and names MQTT, TLS and a self-made certificate (items 1, 2, 11). Acronyms MQTT and TLS are spelled out on first use. The solution is the simplest the two programs offer (items 1, 3); `VerifyPeer` false and the plain client are cases, not part of the solution. Every option in program.cs appears in the Discussion (item 6). The `untrusted` and `wrong-name` refusals say why (the certificate signs itself; it names only 127.0.0.1) and which option loosens the first (`VerifyPeer`, with a warning; the `CertificateAuthorityFile` fix is shown in the solution). The recipe reads alone; See Also targets exist (checked `mqtt5-subscribe-over-websocket-in-csharp`). Voice is plain; no exclamation marks, "simply" or "just". Case ids and claims are specific enough to port (item 12).
