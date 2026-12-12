# Revise mqtt5-check-a-retained-message-from-an-agent: the retained message now arrives at QoS 1
key: revise-mqtt5-check-a-retained-message-from-an-agent-retained-qos
kind: revision
recipe: mqtt5-check-a-retained-message-from-an-agent
depends: []
status: done
## Why
The recipe passed CI on Curl v0.4.0-preview.17 and breaks on preview.19, the book's new pin, in CI run 48881570861 (branch `verify-run/curl-preview-19`, commit 8eab9d11). On every platform, cases `solution` and `qos-cap` print `devices/lamp/state: text off, qos 1` where they expected `qos 0`. Probe why: whether curl preview.19 now subscribes or publishes at a different QoS, and what MQTT 5.0 (section 3.3.1.2 and 3.8.3.1) says the server should send. If curl now does what the standard says, revise the claims; if it does not, write the Curl fault in `Factory/Decisions-Inbox.md` and leave the claims as they are.

Change only what preview.19 changes; keep the recipe's task, title and other cases.
## Acceptance
- [x] The `qos` the recipe claims is the one MQTT 5.0 gives for what curl sends, with the reason in the prose
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48881570861 (branch `verify-run/curl-preview-19`, commit 8eab9d11).
- 2026-12-11 17:22 lane-2: started as author
- 2026-12-11 lane-2 (author): probed with a TCP sniffer between curl preview.19 and surl: curl now sends PUBLISH with fixed-header 0x32 (QoS 1, packet id 1) and gets PUBACK; preview.17 sent QoS 0. MQTT 5.0 (3.3.1.2, 3.8.3.1) lets a client publish at QoS 1 and the broker keeps and delivers at min(published, granted), so surl is right and curl is not at fault: claims revised, no Curl fault filed. solution now claims qos 1; the qos-cap case now uses a `;qos=0` filter (qos=1 no longer caps anything), which lowers the message to qos 0 (seen). seeded/binary stay qos 0 (publish_message). Prose updated. lint clean, verify `verified` (p34), build --only clean. No defaults taken beyond "program is right, book wrong" (curl behaviour matches the standard). review.md still the old one: the runner's review lane must rewrite it; second acceptance box left unticked until then.
- 2026-12-11 17:26 lane-2: verify mqtt5-check-a-retained-message-from-an-agent: exit 0: mqtt5-check-a-retained-message-from-an-agent: verified
- 2026-12-11 17:26 lane-2: review of mqtt5-check-a-retained-message-from-an-agent: a separate reviewer run started
- 2026-12-11 17:29 lane-2: review of mqtt5-check-a-retained-message-from-an-agent: the reviewer run ended after 3 min, exit 0
- 2026-12-11 17:29 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 17:30 lane-2: verify mqtt5-check-a-retained-message-from-an-agent: exit 0: mqtt5-check-a-retained-message-from-an-agent: verified
- 2026-12-11 17:30 lane-2: gates passed; done
