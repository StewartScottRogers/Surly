<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: quic-migrate-keep-a-download-going-across-networks

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc and verified.yml (surl 0.1.18, curl 8.23.0, 2026-12-11, Windows only: every case passes or is skipped by platform), and the bibliography keys and See Also targets. I did not re-run verify.py; I changed no case, and lint reports nothing for this recipe.

1. Fitness (1 to 3): fine. The Problem is the reader's (a laptop moving between networks, a QUIC download that should not restart). The Solution is the one option the pair offers. The recipe says plainly that it does not show the move, and why (administrator rights, no surl option); the Discussion tells the reader to treat the Solution as the command to leave in place. That is honest, and it is the best the test machines allow.
2. Truth (4 to 7): fine, with one note. Claims about the move itself (new UDP socket, nothing before the handshake, same connection ID, observable linkage, not multipath) have no case, but each is cited to `curl-adr-1150` or RFC 9000, so they are restatements of a source, not guesses. The sentence "servers accept it" is the weakest; it is cited, so I left it. The TCP sentence ("when the network changes under it, the transfer fails") has a case only for "TCP is used and the option is ignored", not for the failure; it is general knowledge about TCP and I left it. The refusal (no UDP listener, so exit 56 on Windows, 55 on Linux and macOS) is explained, and each exit code has a paired with and without case.
3. Verification gap (not a fix I can make): verified.yml covers Windows only. The Linux and macOS cases (`server-failure-exit-55-...`) show as skipped there. The status will not be complete until a Linux and macOS run is recorded.
4. Fix, item 9: HTTP/2 was used without being spelled out in this recipe. Now "Hypertext Transfer Protocol version 2 (HTTP/2)" on first use.
5. Fix, item 14: two Discussion paragraphs ran over 60 words. I split the "Only a lost local path is moved" paragraph into the rule and then the evidence (the second surl and the exit codes), and split the `--cert`/`--cacert` paragraph from the `--directory` sentence. No wording changed otherwise.
6. Item 13: the recipe names when not to use it (a change the option cannot ride out: resume instead, linked). Fine.
7. Items 11 and 12: the Problem sentence is enough for an index decision, and the case ids and claims are specific enough for a port. The two "server-failure" pairs carry their platform in the id and the claim.
