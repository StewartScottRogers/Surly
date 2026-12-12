<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: mqtt5-check-a-retained-message-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, recipe.yml (7 cases), recipe.adoc, and verified.yml (verified 2026-12-11 on Windows only: surl-mcp 0.1.18, curl-mcp 0.4.0.0; all 7 cases pass). I did not re-run verify.py. `lint.py` reports nothing for this recipe. Linux and macOS are not yet verified, so the recipe is not fully published.

## Findings

1. Fitness (1 to 3): the Problem and Solution match. The solution case shows the device publishing `on` then `off`, the agent reading `off` at qos 1, a second read and a later curl subscriber agreeing. No change.
2. Truth (4, 5), fixed: the Discussion said `curl` "can still return before the broker has applied the message". No case proves it, so I recast it as what the program does (waits for `exchange_ended`, then reads) and what that guards against. I also dropped "makes the broker useless as a broker for any other client", "without publishing anything" and "the broker keeps a message at the QoS it was published with" in general form (now: "kept the message at that QoS" here). None had a case.
3. Truth (5), fixed: the cap paragraph now says this recipe has no case where a cap raises a message, so "cannot raise" is not claimed.
4. Reader (9), fixed: CONNACK is now spelled out on first use. PUBLISH is named as a packet. PUBACK is removed with the sentence that used it.
5. Truth (7), fixed: the refusal paragraph now says why refusing is the default (an open broker lets anyone who reaches the port publish state) and names `--allow-anonymous` as the loosening. The reason is general reasoning and has no case of its own. The case `no-login-refused` covers the refusal itself.
6. When (13), fixed: added a closing paragraph naming `mqtt5-publish-and-subscribe` for a shell user and `mqtt-check-retained-state-after-a-run` for several devices on MQTT 3.1.1.
7. Length (14), fixed: split the long Discussion paragraphs into one idea each, none over about 60 words.
8. Machine (11, 12): the Problem sentence is enough to select this recipe. Case ids and claims are specific, with exact stdout. No change.
9. Open, for the author: only Windows is verified, so Linux and macOS results will decide whether the `exchange_ended` wait holds there. The earlier review recorded a macOS race in an older version.

The earlier review.md was stale (it described QoS 0 and a different build), so I replaced it. No case in recipe.yml was changed or added.
