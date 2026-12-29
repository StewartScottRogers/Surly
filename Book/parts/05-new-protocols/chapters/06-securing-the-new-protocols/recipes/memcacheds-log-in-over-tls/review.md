<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: memcacheds-log-in-over-tls

Verdict: accept

Checked by its author against Book/REVIEW.md (items 1 to 14), Surl v0.4.0-preview.38 and Curl v0.4.0-preview.33; no separate reviewer has read it.

1. Item 4: that `curl` asks before it sends the password is Curl's documented behaviour (`curl --extended-help`) and was checked byte by byte in the joint test of the two programs (case L4 of Documentation/Planning/Protocols-In-Work/Memcached.md); no case here shows the bytes.
