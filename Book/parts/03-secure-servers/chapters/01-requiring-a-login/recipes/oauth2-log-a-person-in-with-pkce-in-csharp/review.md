<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-log-a-person-in-with-pkce-in-csharp

Independent review, by a reviewer who did not write the recipe. Verdict: accept.

Read against Book/REVIEW.md, 2026-12-24, with surl 0.4.0-preview.32 and curl 0.4.0-preview.31, on Windows only. After the changes below, every case passed in `verify.py` and lint had no findings.

- No change made.
- Open, minor: the test picks a free redirect port and closes it before the app opens it, so another program could take it between the two. The registered address must hold a port, so this is hard to avoid.
- Open, minor: the program is long, about 300 lines. Each case needs its part.
- Linux and macOS have not been run.
