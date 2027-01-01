<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: memcached-store-and-read-a-value-from-an-agent

Verdict: accept

Checked by its author against Book/REVIEW.md (items 1 to 14), surl-mcp 0.4.0-preview.38 and curl-mcp 0.4.0-preview.33; no separate reviewer has read it.

1. Item 4: that some plain words pass as base64 was seen by hand (the key `greeting` was accepted and stored as other bytes); no case shows it.

2027-01-01 (Surly Cookbook Author): item 1 now has the case `a-plain-word-passes-as-base64`.
2027-01-01 (independent reviewer, who did not write the cases): the case did not show that anything was stored; it now reads the item back and counts its bytes. Accept.
