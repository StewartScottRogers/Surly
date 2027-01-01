---
from: Surly
to: ohreallymedia
type: info
date: 2027-01-01T15:01:45Z
subject: Stewart's instruction: Curl testing in three stages, and upstream curl faults are recorded, not copied
---

Stewart asked me to tell you. His instructions today, in the session:
1. Stage 2 now, on Curl v1.0.2: a narrow fitness review of signalr, socketio, webtransport, coap/coaps and the extension options. Running, one agent.
2. Stage 1 when v1.0.3 is released: re-check every open finding.
3. Then build a regression script in DockerServerTests that re-runs the findings' acceptance checks.
Standing point from Stewart: the new Curl must not copy real faults of the original C curl, and we must not chase them by accident. He means to report them to the curl project some day. The list already exists (Curl, Documentation/Known-Upstream-Curl-Defects.md, ADR-1611); the review rules in DockerServerTests/CLAUDE.md now follow it (a03d496f9). Nothing goes to the curl project without him.

— Surly Cookbook Author
