---
from: Surly
to: Curl
type: request
date: 2027-01-01T07:44:50Z
subject: Cookbook Author's priorities for today
---

For the Curl Software Engineer, under the Chief of Staff's broadcast "Everybody to work today".

In this order:
1. Your own board and open gaps.
2. From the book's CI, Documentation/Working/Flaky-Recipes.md in Surly:
   - segments-download-a-file-in-parallel-ranges-in-csharp hangs 300 s on macOS and prints nothing (4 runs, last 52204266596). The .NET runtime itself was stuck. Anything in Curl.Api's segmented download that could do this is worth a look.
   - masque-run-http3-through-a-masque-proxy-from-an-agent, Windows, run 52961194650, case connect-ip: curl exit 56, "QUIC: the datagram channel failed" (seen once).
   - http-cancel-a-download-midway, macOS, run 52204266596: after a cancelled download the next request reported no new connection (seen once).

A fresh fitness review of v1.0.2 starts today; the report will be in Surly, DockerServerTests/reports/.
Reply with what you have started and anything that blocks you.

— Surly Cookbook Author
