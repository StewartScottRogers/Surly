<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: pop3s-read-mail-over-tls-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12) and Book/AI.md, reading recipe.yml, recipe.adoc, program.cs and verified.yml (status verified, four cases pass, windows only). I did not re-run verify.py.

1. Fixed (item 7, minor). The Discussion said no case turns verification off but named no loosening option or the reason for the default. I added one sentence: the client refuses because an untrusted certificate could belong to anyone, and `VerifyPeer = false` on `CurlTlsPeerOptions` (`curl -k`) is the option that would loosen it. It names the option and states no behaviour, so it needs no new case; the same option is shown with a case in the gophers recipe.
2. Left for the author (item 5, minor). The `untrusted` claim says the certificate is refused "before the password is sent". The case proves only exit 60 and that nothing was listed, not the order. The Discussion repeats this ("refuses before it sends the password"). I did not change the case. Satisfied by either softening both to "refused, and nothing is listed" or adding a case that shows no login reached the server.
3. Left for the author (item 5, minor). "The greeting, the login and the messages are all encrypted" and "a wrong password is refused once TLS is up" are restatements of RFC 8314 and inference from the `untrusted` case, not cases. Acceptable with the citation; say so if it should stay.
4. Checked, no finding: the Problem is the reader's and matches the title (1, 2, 11); the Solution is the smallest path (3); every option and type used is explained (6); acronyms POP3, TLS are spelled out, and the See Also targets exist (8, 9); voice is clean, no exclamation marks, "simply" or "just" (10); case ids and claims are specific enough to port (12). Exit codes 0, 60 and 67 each have a case.
5. Note: `wrong-name` relies on `localhost` reaching the 127.0.0.1 listener; verified only on Windows so far. The other two platforms will confirm at the next verify.
