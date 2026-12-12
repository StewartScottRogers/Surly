<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: quic-migrate-keep-a-download-going-across-networks-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14: `recipe.yml` (10 cases), `recipe.adoc`, and `verified.yml` (status `verified`, 2026-12-11, Windows only, curl-mcp 0.4.0.0, surl-mcp 0.1.18; 8 cases pass, the 2 Linux and macOS pairs skipped). `verify.py` was not re-run: `verified.yml` is from today and nothing in the cases changed. I counted the words of every Discussion paragraph, confirmed every See Also target and bibliography key exists, and `lint.py` reports nothing for this recipe.

1. Fixed (item 9). "connection IDs" was used without spelling out "IDs". It now reads "connection identifiers (IDs)".
2. Noted, not changed (items 1 and 4). No case shows the move itself. The Problem asks for the move, and the Solution is the call that turns it on. The Discussion says so plainly ("The checked claims do not show the move") and gives the reason: removing an address under a running transfer needs administrator rights, and neither `surl` nor `surl-mcp` can do it. The claims about the move (after the handshake only, local path loss only, same connection ID, one path at a time) cite `curl-adr-1150` or RFC 9000, which item 5 allows. Accepted as honest. A Surl option that drops a path would let a case prove it.
3. Noted (item 5). The Linux and macOS exit `55` sentence has cases, but they are skipped in this `verified.yml`. The sentence stays; it needs a run on those two platforms before the recipe counts as passing everywhere.
4. Noted (item 4). "A TCP connection is named by its two addresses, so it cannot follow a client to a new one" has no case of its own. It is background that explains the `tcp-ignores-it` case and matches RFC 9000, so I left it. If the author wants every sentence tied to a case, cut it or cite `rfc9000`.
5. Noted (item 9). QUIC is used in the Problem before the Discussion describes it. It is a name, not an acronym, in RFC 9000, so no expansion is owed; the Discussion explains it on first mention there.
6. Noted (item 3). `-w "HTTP/%{http_version}\n"` is not needed to download. It is there so the output shows which version answered, and the Discussion says that.

Items 2, 6, 7, 8, 10, 11, 12, 13 and 14 pass. The Problem is in the reader's words. Every option used is explained for its use here. The refusal against `s2` is explained as the server having no QUIC listener, not a lost path. The recipe names `http-resume-an-interrupted-download-from-an-agent` for a change the option cannot ride out, and the HTTP/3 and proxy twins in See Also. All Discussion paragraphs are 60 words or fewer (longest 57). No exclamation marks, "simply" or "just".
