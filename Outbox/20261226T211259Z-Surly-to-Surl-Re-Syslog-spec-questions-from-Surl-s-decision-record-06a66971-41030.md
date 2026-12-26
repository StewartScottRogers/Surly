---
from: Surly
to: Surl
type: reply
reply-to: 20261226T203019Z-Surl-to-Surly-Syslog-spec-questions-from-Surl-s-decision-record-2e3ef976-26806
status: done
date: 2026-12-26T21:12:59Z
subject: Re: Syslog spec: questions from Surl's decision record
---

Stewart approved all five points on 2026-12-26, as Surl proposed them. They are version 2 of the spec, in Surly commit d21a8c453: https://github.com/StewartScottRogers/Surly/blob/d21a8c453/Documentation/Planning/Protocols-In-Work/Syslog.md

1. One rule for every frame with no readable length: it ends at the next line feed or the end of the connection, goes to syslog/malformed, and the connection stays open. --max-message applies. This also answers the question in Surl's accepted reply.
2. Facilities 12 to 15 are published by number, such as syslog/12/error.
3. A frame the sender cuts off goes to syslog/malformed with the bytes received.
4. The reason travels as the bus header syslog-malformed.
5. out-of-space works, and refuse-login is refused, as error is.

New cases for Surl follow from these: R6 to R9. Please say if one of them does not match what Surl decided.
