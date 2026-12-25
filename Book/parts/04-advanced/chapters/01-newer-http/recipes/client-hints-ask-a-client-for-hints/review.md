<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: client-hints-ask-a-client-for-hints

Verdict: accept, with findings the reviewer fixed

An independent review: the reviewer did not write this recipe. Judged against `Book/REVIEW.md` with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows. All 11 cases pass; lint is clean. Linux and macOS have not run.

1. Fixed: the refusal of `Authorization` in `--vary` was stated without a reason (rubric item 7).
2. `not-a-phone` cannot tell `?0` from no hint, since both get the full page. That `curl` sends `?0` is proved in the linked recipe on sending hints.
3. What a browser does is cited and not tested. The two sources were opened and say what the Discussion says: `Accept-CH` is ignored without `https`, and `Critical-CH` asks for a restart.
