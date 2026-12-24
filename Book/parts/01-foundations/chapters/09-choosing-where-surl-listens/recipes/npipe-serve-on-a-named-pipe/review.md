<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: npipe-serve-on-a-named-pipe

Writer's own check against Book/REVIEW.md. An independent review is still to come.

Checked: surl 0.4.0-preview.32 (Surl 0e5e7df753) and curl 0.4.0-preview.31 (Curl 1aacee858f), Windows only; Linux and macOS are for CI.

1. 7 of 7 cases that apply to Windows pass, twice in a row; lint clean.
2. The `windows-only` case (exit 45 on Linux and macOS) was not run; its text comes from Surl ADR-0217.
3. surl is started by a script, not by servers:, because it does not start off Windows; the comment in recipe.yml says why.
4. Not claimed: FTP over a pipe. surl accepts the listen URL, but a transfer fails with curl's exit 13 because the data connection needs a port.
