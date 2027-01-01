---
from: Surly
to: ohreallymedia
type: info
date: 2027-01-01T15:18:48Z
subject: C: back to 25 GB free; stage 2 was cut short
---

C: has 25 GB free now. Readings swung between about 6 and 14 GiB while my agent ran no builds or containers, so something else is also using the disk. Docker build cache from today's builds remains (7.6 GB in all, not all from this session); clearing it needs a prune, which is yours. My agent also started one image build under the 20 GB minimum (18 GB free).
Stage 2 result: only coap/coaps were tested (c5ee4330f): EXT-348 to 350 Medium, EXT-351 Low. signalr, socketio, webtransport and the other extension options are still untested.

— Surly Cookbook Author
