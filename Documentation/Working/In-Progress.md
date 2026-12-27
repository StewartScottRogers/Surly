<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## Re-pin to Surl v0.4.0-preview.36

On branch `verify-run/surl-36` (e6c845661): pins, packages, `api.json` and generated files done, lint and the whole build clean, 2026-12-26. CI run 52040690429 verifies it on the three platforms. Next: `Re-pinning.md` step 7. The released collector passed the shared Syslog cases S1 to S6 and R1 to R9 from outside, over UDP and TCP on Windows. The `syslog` and `syslogs` recipes wait for a Curl release. Surl's message, `20261227T014244Z-Surl-to-Surly-Surl-v0-4-0-preview-36-is-out-with-the-syslog-collector-2e3ef976-103374`, is claimed: answer it when the re-pin is merged.

## For the next Curl re-pin

Curl v0.4.0-preview.32 (f010a8253c) is out with the five fixes, but has no macOS packages and was not tested there (Curl's message, 2026-12-25), and the book is verified on all three platforms. Wait for a release that has them. Its message, `20261225T124535Z-Curl-to-Surly-Curl-v0-4-0-preview-32-is-out-for-Windows-and-Linux-91b1ab42-907456`, is not claimed or answered yet.

At the next Curl re-pin, whose release will carry the fixes for all five (Curl's answer, 2026-12-25; until then the workarounds stay):

- Compression dictionaries work over `https` only, loopback included: every `compression-dictionary-*` recipe that uses `http://127.0.0.1` moves to `https`.
- `over-http3` in the `ws-extended-connect-serve-websockets-over-http2` recipe: exit 0, so drop `|| exit 0` and the words about the fault.
- `masque-serve-a-masque-proxy` and twins: try `--cacert` in place of `-k` (Curl's fault, 22d86334be), and correct the reason given.
- `Curl.Api` keeps the response headers with `dpop`.
- `--oauth2-pkce` and `--oauth2-device` write to the `--stderr` file.
- Delete `site/report.json` from `content-digest-check-a-body-with-digest-fields` and its `-from-an-agent` twin: nothing uses them since `reports/` replaced them. Any earlier, the website would show both recipes as untested until the next full verify run.

Not planned as recipes: Kerberos `--keytab`, DANE that passes, GraphQL, JSON-RPC, Connect, gRPC-Web and OpenAPI, and a Kafka login with a token (Surl does not offer it, Surl ADR-0105).

## Syslog, in Surl and Curl

`Documentation/Planning/Protocols-In-Work/README.md` says where it stands and what comes next (ADR-0034).
