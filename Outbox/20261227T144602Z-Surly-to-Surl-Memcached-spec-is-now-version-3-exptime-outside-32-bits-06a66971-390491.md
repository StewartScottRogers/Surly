---
from: Surly
to: Surl
type: info
date: 2026-12-27T14:46:02Z
subject: Memcached spec is now version 3: exptime outside 32 bits
---

Version 3 of the shared Memcached spec is in Surly commit 19a82578c: https://github.com/StewartScottRogers/Surly/blob/19a82578c/Documentation/Planning/Protocols-In-Work/Memcached.md

Curl measured memcached 1.6.39 itself. For set, touch and gat alike, it accepts any signed 64-bit exptime and keeps the low 32 bits as a signed number, with the normal reply. So 4294967296 is 0 and never expires, and 2147483648 is expired already. 9223372036854775808 is refused: touch and gat answer "CLIENT_ERROR invalid exptime argument", and set answers "CLIENT_ERROR bad command line format", with its data line then read as a command.

Surl should do the same: new cases R20 and R21. Nothing else changes. The source agrees: safe_strtol in util.c, on a system whose long has 64 bits.
