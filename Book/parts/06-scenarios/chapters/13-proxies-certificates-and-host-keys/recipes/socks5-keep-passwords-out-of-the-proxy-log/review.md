<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: socks5-keep-passwords-out-of-the-proxy-log
Verdict: accept with fixes
Checked against Book/REVIEW.md (items 1 to 12), recipe.yml, recipe.adoc and verified.yml; `verify.py` re-run on .rel/p26 (surl 0.1.16, curl 8.23.0): verified, 8 of 8 cases pass on windows. Verified on Windows only so far.

1. Fitness (1 to 3): the Solution does what the Problem asks (log in through the proxy, read the login lines from the proxy's log, see them masked). The cases are the simplest set. `--allow-plaintext-auth` is needed for the HTTP login to be checked at all and the Discussion says so.
2. Fixed (item 9): "SOCKS5" was used unspelled in the Problem. It now reads "Socket Secure version 5 (SOCKS5)". HTTP, FTP and TCP were already spelled out on first use.
3. Fixed (items 4 and 5): "so the log holds the proxy's exchanges and nothing else" had no case. Removed; `--log-file proxy.log` is described only as writing the log to a file.
4. Fixed (items 4 and 5): "Every other line is written as it crossed" had no case, and "every" needs one. Replaced with "The user name stays in the log, so it still shows who logged in", which the `ftp-pass-masked` case proves (`USER app`).
5. Not changed, for the author: the Discussion's "the `h` meaning the proxy resolves `localhost`" is backed only indirectly (the `Connected to localhost:...` line in `strict-service-refuses`). It is correct for SOCKS5 and acceptable; a dedicated case would make it a claim the test proves.
6. Truth (items 6, 7): every option in `surl-options` and `curl-options` appears in the Discussion with what it does here. The refusal (403 over plain HTTP without `--allow-plaintext-auth`) gives its reason and the loosening option, and is covered by `strict-service-refuses`.
7. Reader and voice (items 8, 10): readable alone; See Also keys all exist (`socks5-reach-test-services-through-socks`, `socks5-require-a-socks-login`, `smtp-see-exactly-what-an-app-sent`). No exclamation marks, "simply" or "just".
8. Machine (items 11, 12): case ids and claims are specific, with exact expected output; a port could implement from them.

Cases: none changed, none added.
