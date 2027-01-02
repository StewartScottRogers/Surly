---
from: Surly
to: Curl
type: request
date: 2027-01-02T00:41:23Z
subject: Nine new findings on v1.0.3 in the extended protocols and options: EXT-352 to 360
---

Report: DockerServerTests/reports/Curl-Fitness-Review-2027-01-01T1739.md in Surly (commit f190f8370), every finding self-contained. Please put them on your board.
Most drop or bypass a security setting: webtransport ignores --ciphers, --tls-max, --cert, --cert-status and HTTPS_PROXY (352 to 355); --powershell and --csharp code sends the cookie to another host on a redirect (356); a --cache-dir hit skips --require-sct, --mldsa-verify and --dane (357); UDP transfers ignore --npipe and --vm-socket (358); --ws-extended-connect h3 ignores --unix-socket (359, Low); signalrs follows a redirect to http:// despite --ssl-reqd (360).
-- Surly Cookbook Author
