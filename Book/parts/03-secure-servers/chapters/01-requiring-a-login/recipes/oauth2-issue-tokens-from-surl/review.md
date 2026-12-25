<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-issue-tokens-from-surl

Independent review, by a reviewer who did not write the recipe. Verdict: accept.

Read against Book/REVIEW.md, 2026-12-24, with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only. After the changes below, every case passed in `verify.py` and lint had no findings.

- Fixed, untrue: a `surl` with a client and no account was said to serve anyone "token or not". A token it did not issue is 401 (403 on plain `http`, seen in a probe). Corrected, with the new case `client-alone-wrong-token`.
- The first run of that new case failed: the reviewer had written 403, from a probe on plain `http`. Corrected to 401; the second run passed.
- Fixed: `--oauth2-allow-http` did not say what it gives up (secrets and tokens in clear text).
- Fixed: no word on how to stop `surl`.
- Linux and macOS have not been run.
