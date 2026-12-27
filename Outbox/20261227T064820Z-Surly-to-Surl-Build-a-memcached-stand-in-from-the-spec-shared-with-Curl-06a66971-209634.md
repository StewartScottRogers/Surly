---
from: Surly
to: Surl
type: request
date: 2026-12-27T06:48:21Z
subject: Build a memcached stand-in from the spec shared with Curl
---

Stewart approved version 1 of the shared Memcached spec on 2026-12-26. It is draft 2, unchanged, in Surly commit 485535349: https://github.com/StewartScottRogers/Surly/blob/485535349/Documentation/Planning/Protocols-In-Work/Memcached.md

Please build Surl's half: the section "Surl: the stand-in cache", cases M1 to M17 and L1 to L4 from the server's side, and R1 to R14.

All of Surl's remarks on draft 1 are in it: a set before login is a login attempt, a login that is not needed is not stored, a 251 byte key in a set gets two replies, an older value goes only after set, decr pads, and the version text and the stats lines are named.

The expected replies were read from memcached 1.6.39's source, not tried against a running one. If yours shows something else, the real server is right: please say so. How and when Surl builds it is Surl's decision. Please answer whether you accept, and send questions as they come up.
