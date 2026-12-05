<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: mqtt5-share-a-subscription-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, section 3.8.4 of the MQTT Version 5.0 OASIS Standard, and the pins in .rel/p23 (release v0.1.16 of Surl with surl-mcp 0.1.16, release v0.4.0-preview.8 of Curl with curl-mcp from package 0.4.0-preview.8) on 2026-12-05: lint 0 findings, verify 3 of 3 cases pass on windows.

## Findings

All are fixed, in `recipe.adoc` only. `recipe.yml` and `share.cs` are unchanged, and no case was added.

1. The recipe never named `surl-mcp` or `curl-mcp` and did not say the program is a Model Context Protocol client ("starts both hosts"). The Solution sentence now names both, and spells out Model Context Protocol (MCP) and software development kit (SDK).
2. URL was not spelled out. Done.
3. The refusal of a client with no login did not say why it is the default. Added the reason, the name of reason code `0x87`, and what `-m 5` on that call does.
4. "As an agent's host may run calls at once (<<mcp-spec>>)" claimed more than the specification gives. It now says that each request carries its own identifier and the next can be sent before the last is answered.
5. The Discussion did not say that the six publishes must fit inside the subscribers' `-m 8`, or that the program publishes anyway if three `SUBACK`s never show. Both added; each restates `share.cs`.
6. "A worker that joins the group after the run" now says the first two workers are gone by then, which is the situation the `late` case tests.
7. The rule that retained messages are not sent for a shared subscription was cited as section 3.3.1.3. Changed to section 3.8.4, where the standard says so. The console recipe cites section 4.8.2 for the same rule; I could not read that section, so I did not check it.

## Left as it is

* Verified on windows only. The recipe stays in `new-protocols` until it has been verified on all three platforms.
* No case checks the exit code of the three `-m 8` subscriptions. The `late` case shows exit `28` for the same kind of call with `-m 3`.
* The comment in `share.cs` says "at most 5 s". That counts the waits only, not the time each `get_exchanges` call takes.
