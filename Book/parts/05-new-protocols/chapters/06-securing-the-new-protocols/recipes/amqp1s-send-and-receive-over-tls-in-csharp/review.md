<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: amqp1s-send-and-receive-over-tls-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), reading recipe.yml, recipe.adoc, program.cs and verified.yml (status verified, all 10 cases pass, Surl.Api 0.1.18, Curl.Api 0.4.0-preview.15, windows, 2026-12-09). I did not re-run verify.py; the recorded result is current.

1. Fixed (minor, item 4/5): the Discussion said "Nobody is asked who they are, so the server cannot tell one client from another." No case tests what the server can tell apart; the sentence was an inference. Replaced with "The request carries no user name, so the server is not told who is sending.", which restates the `anonymous-allowed` case's setup (no Authentication). No case changed.

2. Fitness (items 1 to 3): pass. The Solution sends and receives over `amqp1s` with a trusted certificate; the untrusted-certificate case covers "fail if the certificate does not verify". The loosening options appear only as the Discussion's refusal explanations, each with a case.

3. Truth (items 4 to 7): pass after finding 1. Every Discussion claim maps to a case: plain-refused (67, PLAIN not offered), plaintext-allowed, plaintext-wrong-password, anonymous-allowed, wrong-password, no-login, untrusted-certificate (60), nothing-waiting, needs-a-certificate (58, exit 1). Every option used (`ListenUrls`, `CertificateFile`, `KeyFile`, `Accounts`, `AllowPlaintextAuthentication`, `AllowAnonymous`, `Authentication`, `CertificateAuthorityFile`, the `CancellationToken`) is explained as it works here. The refusals say why PLAIN and ANONYMOUS are off by default and which option loosens each.

4. Note, no change (item 5): the comparisons to `curl -u`, `--cacert` and `curl -m` are analogies the test does not prove; they are phrased as "as ... does", which I judged acceptable as pointers.

5. Reader and machine (items 8 to 12): pass. Acronyms (AMQP, TLS, SASL) are spelled out on first use; `Curl.Api`/`Surl.Api` are package names. No exclamation marks, "simply" or "just". Case ids and claims state codes (67, 60, 58) and the exact output, enough for a port to implement without the prose.
