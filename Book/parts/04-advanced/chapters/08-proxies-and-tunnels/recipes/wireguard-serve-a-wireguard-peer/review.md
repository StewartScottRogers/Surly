<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: wireguard-serve-a-wireguard-peer

Writer's own check against Book/REVIEW.md. An independent review is still to come.

Checked: surl 0.4.0-preview.32 (Surl 0e5e7df753) and curl 0.4.0-preview.31 (Curl 1aacee858f), Windows only; Linux and macOS are for CI.

1. 10 of 10 cases pass, twice in a row; lint clean.
2. Keys are test keys that decode to an English sentence saying so; `public-key.sh` shows how a reader derives a public key with openssl. Its case skips macOS, whose LibreSSL was not tried.
3. `stranger`, `wrong-address` and `no-route-onward` are the same exit 28 to the client; the Discussion says so, and the C# and agent twins show how the server tells them apart (its events).
4. Program finding: surl refuses a peer with no client only when another --wireguard option is given; `surl wireguard://127.0.0.1:0/` alone starts a peer nobody can use. The case gives the key, so it does not rest on that.
5. Not claimed: preshared keys, IPv6 inside the tunnel, https inside the tunnel (probed and working, no case).
