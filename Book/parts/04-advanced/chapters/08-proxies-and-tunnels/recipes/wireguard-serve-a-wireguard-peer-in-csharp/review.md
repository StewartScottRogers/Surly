<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: wireguard-serve-a-wireguard-peer-in-csharp

Writer's own check against Book/REVIEW.md. An independent review is still to come.

Checked: surl 0.4.0-preview.32 (Surl 0e5e7df753) and curl 0.4.0-preview.31 (Curl 1aacee858f), Windows only; Linux and macOS are for CI.

1. 4 of 4 cases pass, twice in a row; lint clean.
2. The server's own key is made at start and read from WireGuardPublicKey, so no server key is in the program; client keys are test keys.
3. Program finding: Surl.Api starts with an empty WireGuardPeers and WireGuardAcceptAnyPeer off, though its documentation says that start is refused. No case rests on it.
