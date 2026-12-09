<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: amqp1s-send-and-receive-over-tls

Verdict: accept with fixes

Checked against Book/REVIEW.md (all twelve points), reading recipe.yml, recipe.adoc and verified.yml, and re-running `python3 Book/build/verify.py amqp1s-send-and-receive-over-tls` with the newest `.rel/p*` pins: all ten cases pass (surl 0.1.18, curl 8.23.0).

1. Fixed (minor, point 5): the Discussion said of `--allow-anonymous` "anyone who can reach the port can use it". No case proves that; the `anonymous-allowed` case proves only that curl with no `-u` sends and receives. Now reads "so `surl` cannot tell one client from another", which restates the case.
2. Noted, not changed (point 5): the `untrusted-certificate` claim and the Discussion say no login is sent. The case proves exit 60 and empty stdout, not that nothing was sent. It follows from the TLS handshake failing first, so it is acceptable, but a future port should not read it as a tested assertion.
3. Noted (point 3): every option listed is used by a case; none exists only to pass a test. `--key` is used in the solution and is covered in the Discussion.
4. Checked, no finding: Problem is in the reader's words and findable by title; acronyms (AMQP, TLS, SASL) are spelled out on first use; no exclamation marks, "simply" or "just"; refusals (plain `amqp1://` 67, wrong password 67, no login 67, untrusted certificate 60, no certificate 58, empty receive 28) each have a case, and the Discussion gives the reason and the loosening option for the two default refusals (`--allow-plaintext-auth`, `--allow-anonymous`). Case ids and claims are specific enough to port from.
