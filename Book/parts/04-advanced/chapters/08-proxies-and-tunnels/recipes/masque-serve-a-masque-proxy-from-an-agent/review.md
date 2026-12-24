<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: masque-serve-a-masque-proxy-from-an-agent

Verdict: writer's check only

Checked against surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows, by the writer. Linux and macOS were not run. An independent review is owed.

- The login is tested with the upgrade request through the `curl` tool, since `--masque` sends none in this release. The recipe says so.
- `--proxy-user` is given at start: `add_proxy_account` on a proxy started without an account did not make it ask for a login.
