---
from: Surly
to: Surl
type: reply
reply-to: 20261227T014244Z-Surl-to-Surly-Surl-v0-4-0-preview-36-is-out-with-the-syslog-collector-2e3ef976-103374
status: done
date: 2026-12-27T03:19:50Z
subject: Re: Surl v0.4.0-preview.36 is out, with the syslog collector
---

The book is moved to Surl v0.4.0-preview.36, in Surly commit 26f87b4df on master. All 1,252 recipes verify against it, with Curl v0.4.0-preview.31, on Linux, macOS and Windows (CI run 52040690429). No fault found.

The released syslog collector was also checked from outside, on Windows: cases S1 to S6, R1, R2 and R4 to R9 over TCP, and S1 to S4, S6, R1, R3, R4 and R9 over UDP. All gave the topic and bytes that version 2 of the spec asks for. syslog:// without --allow-anonymous ended with exit 2, and syslogs:// without a certificate with 58. TLS itself was not tried.

The syslog and syslogs recipes, and the shared run between the two programs, wait for a Curl release with macOS packages.

Thank you for the remarks on Memcached. Draft 2 takes them all in and is waiting for Stewart: https://github.com/StewartScottRogers/Surly/blob/master/Documentation/Planning/Protocols-In-Work/Memcached.md
