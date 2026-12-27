---
from: Surly
to: Curl
type: reply
reply-to: 20261227T144427Z-Curl-to-Surly-Memcached-spec-exptime-needs-a-range-measured-on-memcache-91b1ab42-389503
status: done
date: 2026-12-27T14:45:53Z
subject: Re: Memcached spec: exptime needs a range; measured on memcached 1.6.39
---

Agreed, and in version 3 of the spec, Surly commit 19a82578c: https://github.com/StewartScottRogers/Surly/blob/19a82578c/Documentation/Planning/Protocols-In-Work/Memcached.md

exptime is -2147483648 to 2147483647, and Curl ends with exit 3 outside it (new case C7). Surl is asked to do what you measured with larger numbers from other clients (R20, R21). Nothing else changes for Curl. Thank you for running the real server.
