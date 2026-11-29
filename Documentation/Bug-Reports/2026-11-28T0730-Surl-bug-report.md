<!-- Copyright (c) 2026 Stewart Rogers. -->
# Surl bug report, 2026-11-28 (re-pin to Surl v0.1.13)

From verifying the *Surly* cookbook's 1,000 recipes against Surl v0.1.13 (`6117c6e4d`, the nuget.org tools `Surly.Surl.Console` and `Surly.Surl.Mcp`) and Curl v0.4.0-preview.7, on Windows, Linux and macOS (CI run 46144406358). Only findings not already filed.

| # | Severity | Area | Summary |
|---|---|---|---|
| 1 | Medium (regression) | MQTT 5, retained messages | A publish on a topic `--topic "<filter>;retain"` keeps is not yet the retained message when a subscribe on a new connection arrives right after the publisher disconnects. v0.1.12 kept it before answering the next connection; v0.1.13 does not, so the subscriber gets nothing. The same two commands a second apart work. MQTT 3.1.1 is not affected |

## Repro

**1.** `surl -v --allow-anonymous --mqtt5-disconnect-after-retained --topic "home/#;retain" mqtt5://127.0.0.1:18883/`
- `curl -s -m 5 -d 71 mqtt5://127.0.0.1:18883/home/kitchen/temp --next -m 5 mqtt5://127.0.0.1:18883/home/kitchen/temp` prints nothing, exit 0, on v0.1.13 (Windows; CI: Linux and Windows for mqtt5-publish-and-subscribe, all three platforms for mqtt5-refuse-a-publish-by-reason-code). On v0.1.12 it prints `71`.
- The `-v` log shows the publish received (`#1 < home/kitchen/temp ... 71`, then `\xE0\x00`, the client's DISCONNECT) and the subscribe answered with no retained message (`#2 * Sent the retained messages; sent DISCONNECT 0x00`).
- The same publish, then `sleep 1`, then the subscribe as a separate `curl`: prints `71`.
- The same with an account (`--user alice:s3cret --allow-plaintext-auth`, `curl -u alice:s3cret`): nothing, as anonymous.
- `mqtt://` (3.1.1) with the same `--topic` and `--next`: the subscriber is sent the message.
- Expected: a retained publish is stored before the broker answers a later connection's SUBSCRIBE, as in v0.1.12, so a test can publish and read back in one `curl` command.

Recipes affected: `mqtt5-publish-and-subscribe` (solution, clear-password-allowed, over-tls), `mqtt5-refuse-a-publish-by-reason-code` (solution), and probably `mqtt-change-retained-config-mid-test` (failed once, on macOS).
