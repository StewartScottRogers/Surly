# Revise mqtt5-share-a-subscription: the second-run-retained-first case races on Linux
key: revise-mqtt5-share-a-subscription-retained-race
kind: revision
recipe: mqtt5-share-a-subscription
depends: []
status: ready
## Why
Review shift 1 (commit a766b46b, 2026-12-05) added the case `second-run-retained-first`: run `share.sh` again against the same broker and expect the monitor's first message to be the retained `job-6` from the earlier run. On Linux CI it fails in three of four runs (runs 47565581588, and 47601282568 twice; it passed in 47584941379), always with stdout `ping` where `job-6` was expected. It passes on Windows and macOS.

The likely cause: `share.sh` starts publishing `ping` to `jobs` while the monitor may not have subscribed yet. If the pings are retained, or the retained `job-6` is replaced before the monitor's SUBSCRIBE reaches the broker, the monitor's first message is a `ping`. The claim then depends on which process wins, not on MQTT's retained-message rule. Confirm the cause in `share.sh` before changing anything.
## Acceptance
- [ ] The case checks the retained-message rule without a race: for example, the monitor subscribes (and is seen subscribed) before the second run publishes anything, or the case reads the retained message with its own subscriber, or the claim is reworded to what is certain
- [ ] `verify.py mqtt5-share-a-subscription` passes ten runs in a row on this machine, and the Discussion's claim matches the case
- [ ] A fresh review (the runner's review lane) gives accept
## Log
- 2026-12-05 operator: filed from CI on master after the Curl v0.4.0-preview.11 re-pin; the race is in the recipe, not in Curl or Surl.
