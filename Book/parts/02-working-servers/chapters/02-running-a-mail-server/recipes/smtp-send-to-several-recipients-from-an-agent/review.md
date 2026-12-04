<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-send-to-several-recipients-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc and verified.yml, with the pins in .rel/p23 (surl-mcp 0.1.16, curl-mcp 0.4.0-preview.8, Surl source d865bc0e1) on windows, 2026-12-03: after the fixes, lint has 0 findings, 9 of 9 cases pass and the book builds.

## Findings

All are fixed. The eight cases that were there are unchanged.

1. Missing case, added: `unknown-silent`. `unknown-in-domain` claims a `250` answer and no event for the unknown address, but its program prints neither the reply nor anything after Gus's event. The Discussion's statement that a wait reaching its bound answers `timed_out` without a tool error had no case either. The new case reads the reply to `nobody@example.com` from `get_exchanges` and waits 2000 ms after Gus's event.
2. Program changed to carry that case (`send-notice.cs`): a `quiet` argument; the exchange-reading code moved into a `Conversation` function that `exchange` and `quiet` share; `seen` is now declared outside the delivery loop; the header comment lists `quiet`.
3. "Delivery is asynchronous" had no case, and the Surl source at the pin awaits the mail store before it answers the message (`SmtpSession.DeliverAsync`). The sentence now says why the program waits: it does not assume the mail has arrived, and a real test cannot see when the app sends. The matching comment in the program is changed too.
4. Removed three claims that no case covers: "Deliveries happen in order"; "nothing in it names him" (the case reads only the `To` field); "A non-zero exit is also marked as a tool error". A scratch run showed the last two to be true of this pin, so either can return with a case.
5. `--crlf` does nothing in this recipe, because the fixture already has carriage return and line feed ends (rubric 3). The unproven "harmless for one that has not" is gone. The Discussion now says what the option does, cites `curl-manual` (added to `references` and See Also) and says it is there for the reader's own file. The option stays because the program passes it.
6. The unknown-address paragraph now quotes the reply, cites `surl-readme` for the reason, says "the reply" is what a sender cannot learn from, and states the two-second wait as the evidence for no other event.
7. Rubric 7: the refusal of Carol now names `--mail-domain` as what decides which domains the server takes mail for.
8. Rubric 9: Model Context Protocol (MCP), Simple Mail Transfer Protocol (SMTP) and Uniform Resource Locators (URLs) are now spelled out.
9. `protocols` listed `imap`, but the recipe starts only an `smtp://` listener and reads mail with `surl-mcp`'s tools. It is now `[smtp]`.
10. "`get_exchanges` shows why the server can serve all three from one message" claimed a reason the exchange does not give. It now says the exchange shows that one message served all three.

## Outside this recipe

The console sibling, `smtp-send-to-several-recipients`, also says "Delivery is asynchronous". It was not changed here; finding 3 applies to whoever revises it.
