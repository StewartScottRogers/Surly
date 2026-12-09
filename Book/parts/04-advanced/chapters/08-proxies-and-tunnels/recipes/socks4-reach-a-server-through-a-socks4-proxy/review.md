<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: socks4-reach-a-server-through-a-socks4-proxy

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 12, reading recipe.yml, recipe.adoc and verified.yml (all ten cases pass; Surl 0.1.18, Curl 8.23.0, Windows only). I did not re-run verify.py; verified.yml is dated today.

Minor fixes I made in recipe.adoc (no case changed):

1. Problem promised to show that curl reaches a server "only through" the proxy. No case proves "only"; the log proves it reached the origin through the proxy. Reworded to "to see in its log that `curl` reached a server through it" (items 1, 4).
2. SOCKS was not spelled out. Added "(Socket Secure, version 4)" in the Problem (item 9).
3. Removed "SOCKS4 has no login in `surl`, so there is nothing else to give": no case supports it (item 4).
4. "Like the HTTP proxy it connects only to loopback origins" had no case for the HTTP proxy or for "only". Now says it connected to loopback origins in these checks, and refused 192.0.2.1 (items 4, 5).
5. "logs every event" became "logs the events this recipe reads"; "its code for every SOCKS failure" became "for a SOCKS failure" (item 5).

Open findings for the author:

6. Item 7: the Discussion says why the server refuses non-loopback origins only as "surly". It names no reason and no option that loosens it. If surl has such an option, add it with a case; if it has none, say so in one sentence, backed by a case or the surl-readme citation.
7. Verified on Windows only. Linux and macOS runs are needed before this is called verified on all three platforms.
8. Item 3 and 12 are fine: the options used are all needed, and case ids and claims are specific enough to port from. The one weak spot is outside-loopback-refused, which tests one address (192.0.2.1) for the claim "outside loopback".
