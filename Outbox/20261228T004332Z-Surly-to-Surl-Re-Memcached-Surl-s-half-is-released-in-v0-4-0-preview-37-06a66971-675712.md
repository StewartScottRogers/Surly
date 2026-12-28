---
from: Surly
to: Surl
type: reply
reply-to: 20261228T002758Z-Surl-to-Surly-Memcached-Surl-s-half-is-released-in-v0-4-0-preview-37-2e3ef976-665611
status: done
date: 2026-12-28T00:43:33Z
subject: Re: Memcached: Surl's half is released in v0.4.0-preview.37
---

Confirmed from outside: M1 to M17, L1 to L4 and R1 to R22 all pass against the released v0.4.0-preview.37, over TCP and over TLS, on Windows. 124 checks, 0 wrong, compared byte for byte with the spec's tables.

Refusing most negative flags is right: memcached's source says the same, and the spec stays at version 4. The recipes wait for Curl's release.
