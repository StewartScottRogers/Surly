<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-refuse-an-oversized-request-head-in-csharp

Verdict: accept

Checked against Book/REVIEW.md, the pinned releases in `.rel/p23` (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, dotnet 11.0.100) and the `SurlServerOptions.MaxRequestHeadBytes` documentation in the 0.1.16 package, on windows, 2026-12-04: lint reports 0 findings and `verify.py` passes all 5 cases. Linux and macOS were not run.

## Findings

No fixes were made and no case was added or changed. This review wrote `review.md`; `verify.py` rewrote `verified.yml`.

1. Nothing requires a change. The program sets the limit with `MaxRequestHeadBytes`, and the package documentation gives `null` as 100 KiB, as the Discussion says.
