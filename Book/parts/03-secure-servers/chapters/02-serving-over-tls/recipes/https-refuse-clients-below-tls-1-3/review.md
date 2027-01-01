<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: https-refuse-clients-below-tls-1-3
Verdict: accept
Checked against local builds on 2026-11-19 (not releases): surl 1.0.0 (Surl commit 763754785), Curl port 8.22.0 (Curl commit b9ca725077): 8 of 8 cases pass on windows.
## Findings
1. Truth (4): every claim in the Discussion is a case; certificates come from setup:, never fixtures.
2. Fitness (1): the Solution answers the Problem as stated; loosening options are shown refused where named.
3. Not covered: --tlsv1.0 and --tlsv1.1 (loosening, cited only), the exact curl wording of the failed handshake (library dependent).
- Platform (2026-11-19, CI run 44662810792): macOS: surl's SslStream serves TLS 1.2 at most (Surl ADR-0010), so solution, default-client-negotiates-1-3, refusal-leaves-server-running are [windows, linux]; new [macos] case shows the 35. Prose says the recipe cannot be followed on macOS.

## Review of 2027-01-01

Verdict: accept with fixes

Reviewed on 2027-01-01 by a reviewer who did not write the recipe, against `Book/REVIEW.md` items 1 to 14 and the changes since 2026-12-27. `lint.py` and `verify.py --no-write` were run on Windows with the pins of Surl 1.0.0 and Curl 1.0.2, after the fixes: verified. The sections above describe earlier text.

1. Item 4: cited `surl-readme` for the TLS 1.0 and 1.1 remark; softened the claim about the wording of the exit 35 line.
2. Item 8 and 13: the certificate pointer is now a link.
3. Item 9: HTTP spelled out. Item 14: split the long paragraphs.
