<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-extended-connect-open-a-websocket-over-http2-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, with `recipe.yml`, `recipe.adoc`, `program.cs` and `verified.yml` read in full, and `verify.py` run against the pinned programs (.rel/p34: Surl.Api 0.1.18, Curl.Api 0.4.0-preview.19): all 7 cases pass. `lint.py` reports nothing for this recipe after the fixes.

1. Fitness (items 1 to 3): met. The Solution does what the Problem asks, and Kestrel is used only because `Surl.Api` has no extended `CONNECT` server, which the Discussion says. Not fixed, for the author: the title says "HTTP/2 or HTTP/3" but the recipe only does HTTP/2 and says so. A reader with an HTTP/3 problem finds it and is not served. Suggest dropping "or HTTP/3" from `title:` in `recipe.yml`; I left the title because it is part of the specification.
2. Truth, claims without a case (items 4 and 5). Fixed, minor: the Discussion said the body is "the data of each message the server sends, until it closes". The test proved one message, so it now says "the message the server sends". It also said curl's `-d` sends its data as one text message, which no case in this recipe shows, so I removed it. The statement that a `CurlRequest` has no member for message data stays, as a statement of what the program does not do.
3. Truth, platforms (item 5). Fixed, minor: "This works the same on Linux, macOS and Windows." is not backed, since `verified.yml` lists Windows only. It now says it has been verified on Windows only so far. Restore the original line once the other two platforms verify.
4. Refusals (item 7). Fixed, minor: the 400 from the HTTP/2 server now says why (HTTP/2 has no upgrade), and the `h3` refusal says why (HTTP/3 always runs over Transport Layer Security, which `ws://` does not). No loosening option exists for either, and the Discussion does not claim one.
5. Acronyms (item 9). Fixed, minor: spelled out Request for Comments (RFC) and Transport Layer Security (TLS), and said HTTP/3 runs over QUIC. Not expanded because they are names, not acronyms the reader needs: ASP.NET Core, Kestrel, `SETTINGS_ENABLE_CONNECT_PROTOCOL`.
6. Standing alone (item 8). Fixed, minor: See Also linked `<<ws-extended-connect-open-a-websocket-over-http2-from-an-agent>>`, which does not exist yet (task 0478 is in the Backlog), so the link points at nothing. I removed that bullet. Restore it when that recipe is published.
7. When not to use (item 13). Met by "When your server speaks only the HTTP/1.1 upgrade, leave the option off". Added a pointer to `https-move-a-client-to-http3` for the HTTP/3 reader, which is the nearby problem this recipe does not solve.
8. Paragraph length (item 14). Fixed, minor: four Discussion paragraphs ran 75 to 100 words. Split into one idea each, none over about 60 words. No claim was changed by the split.
9. Options (item 6). Met: `ws-extended-connect` with `h2`, `h3` and a wrong value, and the misspelt name, each have a case and a statement of what they do here.
10. Machine (items 11 and 12). Met. The Problem decides the match from the index alone, and each case id carries a claim with exit code names and numbers, enough to port. One note: the `h3-needs-wss` claim in `recipe.yml` says "TLS" unexpanded. It is the specification, so I did not touch it, and the prose now spells it out.
11. Voice (item 10). Met: no exclamation marks, no "simply" or "just".

No cases were changed or added.
