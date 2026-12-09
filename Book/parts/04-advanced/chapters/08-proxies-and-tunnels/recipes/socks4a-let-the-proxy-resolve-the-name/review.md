<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: socks4a-let-the-proxy-resolve-the-name

Verdict: accept with fixes

Checked against Book/REVIEW.md and Book/AI.md: read recipe.yml, recipe.adoc and verified.yml (verified, all 7 cases pass, Windows only, surl 0.1.18, curl 8.23.0). I did not re-run verify.py; prose edits do not change the cases.

1. Fitness (1-3): pass. The Solution does what the Problem says: the name `localhost` goes to the proxy, and the log cases show it. The `--resolve` and `socks4://` cases are comparison, and the Discussion uses them to explain the difference. They are not padding.
2. Minor fix made (rubric 4, 5): "its code for every SOCKS failure" had no case behind "every". Now "for a SOCKS failure".
3. Minor fix made (rubric 4): the parenthesis "a `socks4://` and a `socks4a://` listener serve the same two versions" was untested. It now says only what the cases showed: the one `socks4a://` listener served both a `socks4a://` and a `socks4://` request.
4. Minor fix made (rubric 8): "Like the HTTP proxy, the server connects only to loopback origins" pointed at another recipe without naming it. Now "The server connects only to loopback origins", still cited to `surl-readme`.
5. Open, for the author (rubric 4): the first Discussion paragraph says SOCKS4 can name the destination only as an IPv4 address and that the server relays bytes without reading them. No case proves either. They are background on the protocol; a citation key in the bibliography for the SOCKS4 and SOCKS4a specification would cover them. I did not add one.
6. Open, for the author (rubric 7): the 5B refusal is explained (the server cannot resolve `origin.test`), but the Discussion does not say why that is the default or whether a Surl option would loosen it. It cites only the loopback-only rule. If no option exists, one sentence saying so would satisfy it.
7. Acronyms (rubric 9): HTTP and IP are spelled out. "SOCKS" is used from the Problem on without expansion; it is the protocol's name and is not expanded in its specifications, so I left it.
8. Voice (rubric 10): plain and dry; no exclamation marks, "simply" or "just".
9. Machine (rubric 11, 12): the ids and claims are specific, including the byte pattern, `5A` and `5B`, the `HostNotFound` text and exit 97. A port could implement from them.
10. Coverage note: verified on Windows only; Linux and macOS are not yet recorded in verified.yml.
