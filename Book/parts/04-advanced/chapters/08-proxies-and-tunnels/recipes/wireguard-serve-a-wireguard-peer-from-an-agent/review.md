<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: wireguard-serve-a-wireguard-peer-from-an-agent

Writer's own check against Book/REVIEW.md. An independent review is still to come.

Checked: surl 0.4.0-preview.32 (Surl 0e5e7df753) and curl 0.4.0-preview.31 (Curl 1aacee858f), Windows only; Linux and macOS are for CI.

1. 4 of 4 cases pass, twice in a row; lint clean.
2. surl-mcp must be started with --allow-non-loopback to serve inside the tunnel; the recipe says so and has the refusal as a case. The generated mcp.json does not carry the option, so the Discussion tells the reader to add it.
