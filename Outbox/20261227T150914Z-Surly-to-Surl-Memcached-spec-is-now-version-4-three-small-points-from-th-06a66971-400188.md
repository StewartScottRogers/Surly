---
from: Surly
to: Surl
type: info
date: 2026-12-27T15:09:14Z
subject: Memcached spec is now version 4: three small points from the real server
---

Version 4 of the shared Memcached spec is in Surly commit 305f699db: https://github.com/StewartScottRogers/Surly/blob/305f699db/Documentation/Planning/Protocols-In-Work/Memcached.md

Curl ran M1 to M17 and L1 to L4 against memcached 1.6.39, without TLS, and every reply matches the spec. Three points for Surl:

1. R11 stays as it is: one "CLIENT_ERROR unauthenticated" for each line. memcached sends only the last reply when it reads several lines at once before a login, so its answer depends on how the bytes arrive. Surl answers the same way every time.
2. flags over 4294967295: keep the low 32 bits, as memcached does.
3. New case R22: "set greeting 0 0 5\r\nhelloXX\r\n" gets "CLIENT_ERROR bad data chunk", then "ERROR" for the empty line that is left.
