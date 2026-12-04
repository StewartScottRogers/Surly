<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-retry-until-the-server-is-up

Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc` and `verified.yml`, with the pins in `.rel/p23/env.sh` (Surl release v0.1.16, Curl release v0.4.0-preview.8, curl 8.22.0) on Windows, 2026-12-03: `verify.py` reported `verified` on 3 runs of 3 before the fixes below; `lint.py` reported 0 findings.

## Findings

1. Fixed, and a case added: the `delay-doubles` claim says `curl` waits one second before the first retry, but its expectations assert only the two-second wait before the second. I added `delay-doubles-first` to `recipe.yml` (the same command on `{{port7}}`: exit 7, `Retrying in 1 second. 2 retries left.`). No existing case changed.
2. Fixed: "`curl` doubles the wait after each retry" goes further than the cases, which show one doubling. The sentence now cites `curl-manual`.

The earlier review's send-back is answered: the solution now allows 30 retries a second apart, and `start-late.sh` copies `surl.log` to standard error when `curl` fails, which `failure-shows-log` checks. The cause of the one earlier failure of `solution` was never proven; if it recurs, the log will now show whether `surl` listened. Verification covers Windows only.

The rest of the rubric raised nothing.
