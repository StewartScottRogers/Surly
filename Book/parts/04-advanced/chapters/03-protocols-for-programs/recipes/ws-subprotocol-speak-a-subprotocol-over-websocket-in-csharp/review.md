<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-subprotocol-speak-a-subprotocol-over-websocket-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs and verified.yml (status verified, 7 of 7 cases pass, Windows only, Surly.Curl.Api 0.4.0-preview.19). I did not re-run verify.py. Lint output showed nothing for this key.

Minor fixes I made to recipe.adoc (no case changed, none added):

1. Items 14: split three Discussion paragraphs over 60 words (the `ExtensionOptions` paragraph, the in-process server paragraph, the response-body paragraph) into paragraphs of one idea each.
2. Item 4: removed "and a server that insists on its own answer first may close the session". No case shows it; it was a guess.
3. Item 5: removed "Nothing ends the transfer when the subscription completes" and "Reading a body that never ends needs that limit". The cases show the program stops at `complete`; they do not show the transfer would otherwise run on. The paragraph now says what the program does.
4. Item 5: replaced "with the same message the command line gives, before any connection is made" with "with a message that names the option". The refusal cases print the message, but none compares it to the command line or shows that no connection was made.

Findings left for the author:

5. Item 4: "`ConnectWebSocketAsync` takes no extension options, so it cannot turn `ws-subprotocol` on" has no case and no citation. It is the recipe's "when not to use" pointer (item 13), so it should stay, but needs a citation (<<curl-adr-1625>> if it says so) or a case.
6. Item 4: "`Curl.Api` does not wait for STOMP's CONNECTED ... before it subscribes" and "sends no pong, GOODBYE, ACK or DISCONNECT" rest on <<curl-adr-1085>> alone. The cases do not show them: the echo server never replies in the STOMP and WAMP cases, and the graphql case shows only the opening two messages. Acceptable as cited, but a case that has the server record every message after a delayed reply would make them tested.
7. Item 9: NUL (the zero byte, null character) and the frame names (CONNECT, SUBSCRIBE, HELLO) are not explained at first use. NUL is the only acronym; spell it "NUL (null) byte" on first use.
8. Item 12: the unknown-subprotocol case has Part A coverage on Windows only (`verified.yml` lists `windows`); Linux and macOS runs are still due.
9. Items 1 to 3, 7, 8, 10, 11, 13: no findings. The Problem names the three subprotocols and `Curl.Api`; the Solution is one option on one request; the recipe says to use `ConnectWebSocketAsync` for replies or publishing and links the console, agent and plain-WebSocket recipes (all exist). Item 7 does not apply: there is no server refusal, only client-side `FailedInit`, which the Discussion explains.
