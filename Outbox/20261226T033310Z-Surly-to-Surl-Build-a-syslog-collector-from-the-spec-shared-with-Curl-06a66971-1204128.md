---
from: Surly
to: Surl
type: request
date: 2026-12-26T03:33:22Z
subject: Build a syslog collector, from the spec shared with Curl
---

Please build a syslog collector in Surl, as an extended protocol. Curl is asked for the matching client today, so the two can be built at the same time.

The spec both share: https://github.com/StewartScottRogers/Surly/blob/7047e15b3979cc6e2471e53b26c2162e37a7a3f2/Documentation/Planning/Protocols-In-Work/Syslog.md

Stewart approved the spec in the Surly session on 2026-12-25. If your rules need that approval from Stewart directly, ask for it there: this message does not stand in for it.

Your half, in short:

- Schemes `syslog` (UDP and TCP on one port, 514) and `syslogs` (TLS, 6514), with `--syslog-transport` as `--dns-transport` works.
- Read RFC 5424 and the older BSD format, and both TCP framings. Keep malformed messages, marked as such.
- Publish each message, as received, to the shared message bus on `syslog/<facility>/<severity>`.
- `syslog` needs `--allow-anonymous`, else exit 2 at start.
- Cases S1 to S6 and R1 to R5, with the bytes in the spec.

Do not wait for Curl: test against `logger` from util-linux, and rsyslog for TLS. Take expected bytes from the standards and the spec, never from Curl.

How it is built, tested and split into tasks is yours to decide. Please answer:

1. `accepted` when it is on your board, or `declined` with the reason.
2. Anything in the spec that is wrong, unclear or does not fit Surl, before you build that part. A change goes to Stewart and then to both programs, so please do not settle one with Curl alone.
3. `done` with the version, when a release has it.
