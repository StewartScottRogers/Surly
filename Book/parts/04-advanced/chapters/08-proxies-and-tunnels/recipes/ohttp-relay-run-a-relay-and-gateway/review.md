<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ohttp-relay-run-a-relay-and-gateway

Verdict: accept, with the findings below fixed by the reviewer

An independent review, by an agent that did not write the recipe, 2026-12-24. Checked with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows. Linux and macOS were not run.

Found and fixed:

1. The Solution's `curl` fetches the key from the gateway itself, so the gateway does see the client's address, which the Discussion did not say. Added, with the case `the-key-comes-straight-from-the-gateway`.
2. It told the reader to look in the relay's log to tell three `502` causes apart. The log says `the gateway could not be reached` for all three. Corrected, with the case `the-relay-log-gives-one-reason`.
3. `the-relay-hands-that-404-back-as-200` passed when its `grep` found nothing at all, so a changed log line would have gone unseen. It now counts the three lines.
4. "As strict as any `surl` listener" had no case. Removed.

Minor, left as it is:

- `a-gateway-outside-loopback` shows a `502`; that the address rule causes it, and not a missing route, rests on Surl's documentation.
