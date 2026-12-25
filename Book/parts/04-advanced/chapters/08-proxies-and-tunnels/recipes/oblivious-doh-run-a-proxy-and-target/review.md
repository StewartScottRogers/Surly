<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oblivious-doh-run-a-proxy-and-target

Verdict: accept, with the findings below fixed by the reviewer

An independent review, by an agent that did not write the recipe, 2026-12-24. Checked with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows. Linux and macOS were not run.

Found and fixed:

1. `curl` fetches the key from the target itself, so the target does see the client's address, though not with a question. Added.
2. Nothing said that the file given to `--odoh-key` must be kept private. Added.
3. The proxy reaches the target in `the-proxy-checks-the-target` and does not trust it. "Cannot reach" is now "cannot use".

Minor, left as it is:

- The search for the name in the proxy's log is sound: a readable body, posted by the reviewer, does show in that log.
