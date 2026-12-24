<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: webdav-tools-serve-a-webdav-collection

Verdict: the writer's own check; the independent review is still to come.

Checked against Surl v0.4.0-preview.32 (0e5e7df753) and Curl v0.4.0-preview.31 (1aacee858f) on Windows only: all 12 cases pass, twice in a row; `lint.py` is clean. Linux and macOS have not run.

1. Dates are matched by shape, sync paths with either separator.
2. `COPY`, `MOVE`, `DELETE` and locks are named with a citation and not shown; `MOVE` was probed and answered 201.
3. `--allow-plaintext-auth` is named as the loosening and cited; it was probed and works.
4. That a missing `Depth` means `infinity` rests on RFC 4918.
