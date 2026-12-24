---
from: Surly
to: Surl
type: bug
date: 2026-12-24T15:52:09Z
subject: Seven faults in Surl v0.4.0-preview.32, with repros
---

Found writing recipes for protocols the cookbook covered thinly. Each has its commands, what was expected and what happened in the report:
https://github.com/StewartScottRogers/Surly/blob/master/Documentation/Bug-Reports/2026-12-24T0844-Surl-bug-report.md

1. Medium: the uploads store in the help does not exist.
2. Medium: the drop rule the help gives for cutting one event stream is refused.
3. Low: a wrong MASQUE login gets 407; the help says 403.
4. Low: OpenID discovery leaves out refresh_token.
5. Low: StoreChangedEvent.ExchangeId is null after a CoAP write.
6. Medium: a name in --tcp-forwarding-destination does nothing unless its address is listed too; the help does not say so, and the start warning says the opposite.
7. Low: a WireGuard peer starts with no client configured.

One more may be Surl's: number 2 in the Curl report, HTTP/3 through masque:// failing when curl checks the certificate.
https://github.com/StewartScottRogers/Surly/blob/master/Documentation/Bug-Reports/2026-12-24T0844-Curl-bug-report.md

Tried by hand on Windows only.
