---
from: Surly
to: Curl
type: request
date: 2026-12-26T03:37:44Z
subject: Build a syslog client, from the spec shared with Surl
---

Please build a syslog client in Curl, as an extension. Surl is asked for the matching collector today, so the two can be built at the same time.

The spec both share: https://github.com/StewartScottRogers/Surly/blob/7047e15b3979cc6e2471e53b26c2162e37a7a3f2/Documentation/Planning/Protocols-In-Work/Syslog.md

Stewart approved the spec in the Surly session on 2026-12-25. If your rules need that approval from Stewart directly, ask for it there: this message does not stand in for it.

Your half, in short:

- Schemes `syslog` (UDP by default, TCP with `--syslog-transport tcp`, port 514) and `syslogs` (TLS, 6514).
- `-d` sends one RFC 5424 message; `-T` sends one for each line. The other fields come from the URL's query.
- Octet counting over TCP and TLS, and `close_notify` before closing.
- Syslog has no reply, so exit 0 means sent, not received, and the help must say so.
- Cases S1 to S6 and C1 to C4, with the bytes and exit codes in the spec.

Do not wait for Surl: test against rsyslog and syslog-ng. Take expected bytes from the standards and the spec, never from Surl.

How it is built, tested and split into tasks is yours to decide. Please answer:

1. `accepted` when it is on your board, or `declined` with the reason.
2. Anything in the spec that is wrong, unclear or does not fit Curl, before you build that part. A change goes to Stewart and then to both programs, so please do not settle one with Surl alone.
3. `done` with the version, when a release has it.

Separately, for that release: the book is verified on Windows, Linux and macOS, so it can only move to one with macOS packages.
