<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: resumable-upload-take-uploads-that-resume

Verdict: accept. This is an independent review, by a reviewer who did not write the recipe.

Checked against Surl v0.4.0-preview.32 and Curl v0.4.0-preview.31 on Windows only: all 12 cases pass; `lint.py` is clean. Linux and macOS have not run.

1. Fixed: that `curl` without `-f` prints a refusal and exits 0 had no case; new case `login-refused-without-f`.
2. Fixed: the default lifetime cited Surl's README, which does not mention resumable uploads; the text now names `surl --aihelp http`.
3. Probed by hand: with every append cut, the server's log shows four appends before exit 56, which fits "a few tries".
4. Not reviewed: the timing of `upload-expired`, which the writer was changing (now 12 s against 20 s). It passed here.
5. A Surl fault, not the recipe's: the help names an `uploads` store, and the control endpoint of this build answers `no store named 'uploads' has operations`.
