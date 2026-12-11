<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-subprotocol-speak-a-subprotocol-over-websocket

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14) and `Book/AI.md`, with `recipe.yml`, `recipe.adoc` and `verified.yml` read. `verify.py` was re-run on Windows with the `.rel/p33` pins (surl 0.1.18, curl v0.4.0-preview.17): all 10 cases pass. After the fixes, `lint.py` reports nothing for this recipe. No case was changed or added.

1. Fixed (items 2, 11). The Problem named the option (`--ws-subprotocol`) and what it does, so it read as the Solution. It now states the reader's goal: connect, subscribe and watch what the server sends from the command line.
2. Fixed (item 9). STOMP and WAMP were first used in the title and the Problem without being spelled out. The Problem now spells out both. The Discussion still spells them out again, which does no harm.
3. Fixed (items 4, 5). "All three protocols let a server take them so" had no case and is wrong for graphql-transport-ws. Its protocol document has the server close with `4401` when `subscribe` arrives before `connection_ack`. The sentence now says only that a server that will not take an early subscription answers with an error or closes, and cites `graphql-ws-protocol` for the `4401` close.
4. Fixed (item 14). The paragraph starting "After the opening messages" had 66 words. It is now split in two: what `curl` writes, and why the echo server makes `-m 2` and exit 28 necessary.
5. Not fixed, noted (item 4). Several Discussion claims rest on a citation of `curl-adr-1085` and have no case: one text frame per message, `-T` data being replaced, no replies sent (`pong`, `GOODBYE`, `ACK`, `DISCONNECT`), and not checking which subprotocol the server picks. With an echo server only, none of these can be tested yet. Each is cited, so they are acceptable for now. When Surl serves a real subprotocol, or can report frame types and the `Sec-WebSocket-Protocol` it receives, they should become cases. This belongs in the growing Surl request.
6. No finding (item 7). The three refusals are `curl` checking its own argument, not a server refusing, so there is no loosening option to name. The Discussion says what each refusal needs.
7. No finding (items 1, 3, 6, 8, 10, 12, 13). The Solution ends the reader's problem. `-m 2` is there only because the echo server never closes, and the Discussion says so. Every option (`-s`, `-S`, `-v`, `-m`, `-d`, `--extended-help`) is explained for this recipe. All five See Also keys resolve. The voice is right. The case ids and claims are exact enough to port. The when-not paragraph points to the `stomp://` and GraphQL-over-HTTP recipes.
