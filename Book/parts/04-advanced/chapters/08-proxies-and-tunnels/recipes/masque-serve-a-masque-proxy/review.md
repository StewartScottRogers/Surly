<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: masque-serve-a-masque-proxy

Verdict: writer's check only

Checked against surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows, by the writer. Linux and macOS were not run. An independent review is owed.

- Partly possible as planned: curl 0.4.0-preview.31's `--masque` sends no login, so the login is shown with the upgrade request itself, not with an HTTP/3 fetch. The recipe says so. Revisit when curl sends template credentials.
- `-k` is used and not `--cacert`: with `--cacert` 11 of 44 transfers through this proxy failed with exit 56, with `-k` none of 40. Reported as a fault.
- `loopback-still-allowed` and `a-range-allowed` together show that `--proxy-allow-origin` adds a range.
