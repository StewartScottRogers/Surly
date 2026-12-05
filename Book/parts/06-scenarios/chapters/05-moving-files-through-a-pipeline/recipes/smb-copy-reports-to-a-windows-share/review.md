<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smb-copy-reports-to-a-windows-share
Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `verified.yml`, the pinned releases in `.rel/p23` (surl 0.1.16, Curl port 8.22.0), their `--help --auth` text and hand-run probes: after the fixes, `verify.py` reports verified, all 13 cases pass on windows (run twice), and `lint.py` has no findings.

## Findings

All are fixed here.

1. Added case `basic-is-refused`. `--auth ntlmv1,digest` replaces the default methods, so a reader who reads the file with `curl -u` and no `--digest` gets `403`. The recipe did not say so and no case covered it. Added one sentence to the Discussion.
2. Added case `one-connection-each`. The Discussion and the claim of `log-records-the-writes` say each upload is its own SMB connection, but that case's pattern shows two logins and no connection numbers. The new case counts the distinct exchange numbers on the `SMB close` lines. Added "even two from one command" to the Discussion.
3. Added case `warns-of-the-methods` for the claim that `surl` warns on start. The sentence now says that with `--log-file` the warning is in the log.
4. The Discussion said `-o` sends "the empty body" nowhere. The `404` reply has a body (`404 Not Found`). Reworded, and said what `-w "%{http_code}\n"` does there.
5. "Replacing it whole" went further than `rerun-replaces`, whose old and new files are the same length. Removed "whole".
6. The Solution block shows the copy but not the read over HTTP that the Problem asks for. Added the full `curl --digest` command to the first paragraph of the Discussion; the existing case `read-over-http` covers it.
7. "URL" was not spelled out on first use. Fixed.

The cases that were already there are unchanged.

## Not checked

Linux and macOS: `verified.yml` lists windows only.
