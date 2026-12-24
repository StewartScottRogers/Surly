<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: resumable-upload-take-uploads-that-resume

Verdict: the writer's own check; the independent review is still to come.

Checked against Surl v0.4.0-preview.32 (0e5e7df753) and Curl v0.4.0-preview.31 (1aacee858f) on Windows only: all 11 cases pass, twice in a row; `lint.py` is clean. Linux and macOS have not run.

1. `curl` cannot be made to use the draft with `surl`, which always offers tus; the draft is sent by hand from `by-the-draft.sh`, and the Discussion says so.
2. `upload-expired` holds the `HEAD` 6 s against a lifetime of 3 s. On a machine so slow that the first append comes more than 3 s after the creation, the 404 would answer the `PATCH` instead and the message would differ.
3. `curl`'s exit 0 on a 401 without `-f` was probed; the case shows the refusal with `-f`.
4. The `uploads` store the help describes is not held by this build, so expiry is shown with `--fault delay` and not with a seeded upload.
