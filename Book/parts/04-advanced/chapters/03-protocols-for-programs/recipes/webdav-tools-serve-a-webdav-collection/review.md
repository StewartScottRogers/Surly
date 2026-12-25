<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: webdav-tools-serve-a-webdav-collection

Verdict: accept. This is an independent review, by a reviewer who did not write the recipe.

Checked against Surl v0.4.0-preview.32 and Curl v0.4.0-preview.31 on Windows only: all 12 cases pass; `lint.py` is clean. Linux and macOS have not run.

1. Fixed: the server `flaky` serves `share2`, a folder the Solution makes and the Discussion never named; it is named now.
2. Fixed: `COPY`, `MOVE`, `DELETE` and locks cited Surl's README, which does not mention WebDAV. The text now names `surl --aihelp http`. By hand `COPY` was answered 201 and `DELETE` 204; locks were not tried.
3. Probed by hand: `--allow-plaintext-auth` lets `-u` through without `--digest`, and without `--allow-anonymous` or `--webdav` the listing is answered 401, as the Discussion implies.
4. Surl's help says a folder's members are listed by name, so the order the cases match should hold on Linux and macOS.
