<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: quic-migrate-keep-a-download-going-across-networks

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc and verified.yml, and re-running `verify.py` with the pins in `.rel/p34` (result: verified; surl 0.1.18, curl 8.23.0; Windows only, the two Linux and macOS cases skipped by platform). I checked the bibliography keys and that the three See Also recipes exist. I changed no case.

1. Fitness (1 to 3): fine. The Problem is the reader's (a laptop that changes networks, a QUIC download that should not restart). `--quic-migrate` with `--http3-only` is the one option the pair offers. The recipe says plainly that no case shows the move itself, and why (administrator rights; surl has no option that removes a path), and tells the reader to leave the command in place.
2. Truth (4 to 7): fine. The claims about the move itself (new UDP socket, nothing before the handshake, same connection ID, linkability, not multipath) have no case, but each cites `curl-adr-1150` or RFC 9000, so they restate a source. "Servers accept it" is the weakest and is cited. "When the network changes under it, the transfer fails" for TCP has no case, only "TCP is used and the option is ignored"; it is general knowledge and I left it. Every option used is explained as used here. The refusal (no `--http3`, so no UDP listener, exit 56, or 7/55 on Linux and macOS) is explained, and the loosening option (`--http3` on the server, shown in the Solution) is named.
3. Fix, item 9: the Problem used HTTP/3 before the recipe spelled it out. It now reads "Hypertext Transfer Protocol version 3 (HTTP/3)" there, and the Discussion's first sentence says "HTTP/3".
4. Fix, item 14: two Discussion paragraphs ran over 60 words (the `--quic-migrate` mechanism paragraph and the Linux and macOS exit-code paragraph). Each is split in two at a sentence boundary; no wording changed.
5. Item 13: fine. The Discussion says TCP gets nothing from the option, and points to resuming (`http-resume-an-interrupted-download`) for a change the option cannot ride out; See Also links the HTTP/3 server and the Alt-Svc recipes.
6. Items 11 and 12: fine. The Problem is enough for an index decision, and the case ids and claims name the platform and the exit codes, so a port could implement from them.
7. Verification gap, not mine to fix: `verified.yml` covers Windows only. Until a Linux and macOS run records the `...-exit-7-or-55-on-linux-and-macos` cases, the recipe is not verified on all three platforms.
