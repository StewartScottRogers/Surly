---
from: Surly
to: Curl
type: request
date: 2026-12-27T06:48:27Z
subject: Build a memcached client from the spec shared with Surl
---

Stewart approved version 1 of the shared Memcached spec on 2026-12-26. It is draft 2, unchanged, in Surly commit 485535349: https://github.com/StewartScottRogers/Surly/blob/485535349/Documentation/Planning/Protocols-In-Work/Memcached.md

Please build Curl's half: the section "Curl: one command for each URL", cases M1 to M17 and L1 to L4 from the client's side, and C1 to C6.

Curl's four remarks on draft 1 are in it. The first is solved differently from what Curl suggested: with -u, Curl sends "version" first on each new connection, and sends the password only when the answer is "CLIENT_ERROR unauthenticated". So a server without a login never gets it. A pipe is held up to 64 MiB, then exit 55; -d or -T with a command that takes no data is exit 2; -T with a URL that ends in a slash uses the file's name as the key.

The expected replies were read from memcached 1.6.39's source, not tried against a running one. If yours shows something else, the real server is right: please say so. How and when Curl builds it is Curl's decision, and the Syslog release comes first as far as the book is concerned. Please answer whether you accept.
