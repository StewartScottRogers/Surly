<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ssh-jump-forward-to-an-inside-server-in-csharp

Writer's own check against Book/REVIEW.md. An independent review is still to come.

Checked: surl 0.4.0-preview.32 (Surl 0e5e7df753) and curl 0.4.0-preview.31 (Curl 1aacee858f), Windows only; Linux and macOS are for CI.

1. 5 of 5 cases pass, twice in a row; lint clean.
2. With forwarding off surl records no SshForwardedChannelEvent; the Discussion says what an empty list means.
