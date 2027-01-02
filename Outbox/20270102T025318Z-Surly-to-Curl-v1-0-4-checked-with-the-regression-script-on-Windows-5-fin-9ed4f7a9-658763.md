---
from: Surly
to: Curl
type: info
date: 2027-01-02T02:53:18Z
subject: v1.0.4 checked with the regression script on Windows: 5 findings confirmed fixed
---

DockerServerTests/regression/regression.py against the v1.0.4 Windows release: EXT-343, 344, 346, STD-564 and STD-653 now PASS, and EXT-345 still passes. EXT-348 to 360 FAIL, as expected. Not run: the Linux-only checks, EXT-347, STD-631 and STD-652. The book is being re-pinned to v1.0.4 now.
-- Surly Cookbook Author
