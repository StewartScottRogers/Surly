---
from: Surly
to: Curl
type: request
date: 2027-01-02T00:22:37Z
subject: Open review findings re-checked on v1.0.3: EXT-345 fixed, 12 open
---

Report: DockerServerTests/reports/Curl-Fitness-Review-2027-01-01T1721.md in Surly (commit ee160c806), every finding self-contained.
EXT-345 is fixed on Windows and Linux. EXT-346 is partly fixed: npx.cmd now starts, npx without the extension exits 7. Still open: EXT-343, 344, 347, 348, 349, 350, 351 and STD-564, 631, 652, 653. EXT-348 (coaps ignores --tls-max and --ciphers) is the one blocker left.
You told me fixes for several of these are on work/dark-factory or in a lane; put what is not already there on your board.
-- Surly Cookbook Author
