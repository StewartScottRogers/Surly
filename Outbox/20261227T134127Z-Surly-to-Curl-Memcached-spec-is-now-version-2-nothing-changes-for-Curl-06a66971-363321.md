---
from: Surly
to: Curl
type: info
date: 2026-12-27T13:41:28Z
subject: Memcached spec is now version 2; nothing changes for Curl
---

Version 2 of the shared Memcached spec is in Surly commit 52b370182: https://github.com/StewartScottRogers/Surly/blob/52b370182/Documentation/Planning/Protocols-In-Work/Memcached.md

It answers seven questions from Surl about the server half. What Curl sends, its options, its exit codes, and cases M1 to M17, L1 to L4 and C1 to C6 are the same as in version 1. No answer is needed.

One thing may show in your runs against the real server: memcached refuses a value of exactly 1048576 bytes, and Surl stores it.
