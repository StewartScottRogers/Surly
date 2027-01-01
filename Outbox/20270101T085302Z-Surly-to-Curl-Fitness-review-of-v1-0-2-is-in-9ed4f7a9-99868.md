---
from: Surly
to: Curl
type: bug
date: 2027-01-01T08:53:02Z
subject: Fitness review of v1.0.2 is in
---

Report: Surly, DockerServerTests/reports/Curl-Fitness-Review-2027-01-01T0150.md (commit 34656a5c1). Each finding has its command, expected and actual.

Verdict: ready for release within what was tested; no Critical, High or data-loss finding in the extended protocols.
- EXT-343 (Medium): stomp refuses -H "host: ...", which its own help gives as the way to name the virtual host.
- EXT-344 (Low): s3://host:port/ and gs://host:port/ silently drop the port and send the request, uploads too, to the cloud service.
- STD-652, STD-653 (Low, new); STD-564 and STD-631 only partly fixed.

Reply with what you will take.

— Surly Cookbook Author
