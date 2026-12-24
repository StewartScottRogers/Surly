<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ws-subprotocol-serve-a-named-subprotocol

Independent review. Verdict: accept.

Checked 2026-12-24 with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only, by a reviewer who did not write the recipe.

## Findings

- Fixed: the script slept a second before it published. It now waits for the subprotocol's answer, and publishes again after 5 seconds with nothing received.
- Fixed: the script took the first growth of the file for the message; a late WAMP `SUBSCRIBED` would have ended it early.
- Fixed: "The bus keeps nothing" was too broad, since the bus has retained messages. The text now speaks of what a subscription is sent.

## Checks

- Every case passed in `verify.py`; `lint.py` had no findings.
- Read in Surl's source: the server has no signal after a GraphQL or STOMP subscription is made. Only WAMP confirms one.
- Linux and macOS have not been run.
