<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: wireguard-serve-a-wireguard-peer-from-an-agent

Independent review against Book/REVIEW.md, 2026-12-24, by a reviewer who did not write the recipe. It replaces the writer's own check.

Checked: surl 0.4.0-preview.32 (Surl 0e5e7df753) and curl 0.4.0-preview.31 (Curl 1aacee858f), Windows only; Linux and macOS are for CI. surl's own help, decision records and source at that tag were read for the claims no case shows.

**Verdict: accept.**

1. The need for `--allow-non-loopback`, and what else it allows, is stated and has the refusal as a case.
2. `wait_for_event` has a limit of 5 seconds, and the handshake it waits for is over by then, so a slow runner does not change the answer.
3. The client keys are test keys and the program says so.
