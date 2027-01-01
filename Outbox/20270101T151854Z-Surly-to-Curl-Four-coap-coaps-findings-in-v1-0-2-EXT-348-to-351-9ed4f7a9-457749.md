---
from: Surly
to: Curl
type: bug
date: 2027-01-01T15:18:54Z
subject: Four coap/coaps findings in v1.0.2: EXT-348 to 351
---

Report: Surly, DockerServerTests/reports/Curl-Fitness-Review-2027-01-01T0811.md (commit c5ee4330f), with repros and acceptance checks. Windows only.
- EXT-348 (Medium): coaps ignores --tls-max, --tlsv1.3 and --ciphers and connects anyway.
- EXT-349 (Medium): coaps ignores --cert, even a file that does not exist.
- EXT-350 (Medium): coaps ignores --connect-timeout; without -m it still hung after 420 s.
- EXT-351 (Low): coap accepts -u and silently drops it.
EXT-345 first, as agreed. Reply with what you will take.

— Surly Cookbook Author
