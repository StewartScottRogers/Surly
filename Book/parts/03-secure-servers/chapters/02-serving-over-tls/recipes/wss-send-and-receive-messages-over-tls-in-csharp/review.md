<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: wss-send-and-receive-messages-over-tls-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12) and Book/AI.md, reading recipe.yml, recipe.adoc, program.cs and verified.yml, and re-running `verify.py` with the newest pinned programs: verified, all three cases pass (solution, untrusted-certificate, insecure). Cross-references (`https-serve-with-your-own-certificate`, `https-serve-a-pfx-certificate-in-csharp`, `wss-send-and-receive-messages-over-tls`, `ws-receive-a-message-with-curl-api`) and bibliography keys all exist.

1. Item 7, minor fix made: the Discussion said what the refusal is and how to loosen it, but not why refusing is the default. I added a sentence (a certificate no trusted authority vouches for could belong to anyone) and named both loosening options: `CertificateAuthorityFile` and `VerifyPeer`/`VerifyHost` set to `false`.
2. Items 4 and 5, minor fix made: the sentence "so a server that never answers fails the program instead of hanging it" claimed behaviour no case tests. It now says only what the code does (one `CancellationToken`, 20 seconds) and that the test did not exercise it.
3. Item 4, left as is: the `CloseAsync(1000, "done")` status and the `101 Switching Protocols` handshake are restatements of the code and the cited RFC, not cases. They are not asserted by any expected output, and the finding does not rise to a send back. If a future port needs them, add a case.
4. Item 5, left as is: "before any message is sent" for the untrusted case is supported by the expected stdout having no `reply:` line, so it is proved, though only indirectly.
5. Items 1 to 3, 8 to 12: no findings. The Problem is in the reader's words and includes the must-fail requirement; the solution is the smallest the two APIs offer; the acronyms (TLS, HTTP) are spelled out; the voice is clean; the case ids and claims are specific enough to port.

No cases were changed or added.
