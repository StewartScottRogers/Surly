<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: wireguard-serve-a-wireguard-peer-in-csharp

Independent review against Book/REVIEW.md, 2026-12-24, by a reviewer who did not write the recipe. It replaces the writer's own check.

Checked: surl 0.4.0-preview.32 (Surl 0e5e7df753) and curl 0.4.0-preview.31 (Curl 1aacee858f), Windows only; Linux and macOS are for CI. surl's own help, decision records and source at that tag were read for the claims no case shows.

**Verdict: accept, minor findings fixed.**

1. Fixed: `WireGuardPrivateKey` takes the key itself, where the console option takes a file. The Discussion now says so.
2. Fixed: the choice of client key was a negated condition; it now reads forwards.
3. The events are read straight after the transfer without a wait. That is safe: `FindEvents` and `Exchanges` first catch up with what the server has published.
4. The client keys are test keys and the program says so. The wg-quick file is deleted after use.
