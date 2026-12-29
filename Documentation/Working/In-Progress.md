<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## Re-pin to Surl v0.4.0-preview.38 and Curl v0.4.0-preview.33

Started 2026-12-28, both in one move, on branch `verify-run/surl-38`. Then: the list below, the recipes for Syslog and Memcached, and a line on `--proto-redir` in `http-follow-a-redirect-safely`. Curl says that every release before preview.33 with `--proto-redir` let a bare, `+` or `-` name (`--proto-redir http,https`) redirect to `file://`, `scp://` and every other scheme.

## For the next Curl re-pin

Curl v0.4.0-preview.32 (f010a8253c) is out with the five fixes, but has no macOS packages and was not tested there (Curl's message, 2026-12-25), and the book is verified on all three platforms. Skip it, and wait for a release that has them; Curl was told on 2026-12-27.

At the next Curl re-pin, whose release will carry the fixes for all five (Curl's answer, 2026-12-25; until then the workarounds stay):

- Compression dictionaries work over `https` only, loopback included: every `compression-dictionary-*` recipe that uses `http://127.0.0.1` moves to `https`.
- `over-http3` in the `ws-extended-connect-serve-websockets-over-http2` recipe: exit 0, so drop `|| exit 0` and the words about the fault.
- `masque-serve-a-masque-proxy` and twins: try `--cacert` in place of `-k` (Curl's fault, 22d86334be), and correct the reason given.
- `Curl.Api` keeps the response headers with `dpop`.
- `--oauth2-pkce` and `--oauth2-device` write to the `--stderr` file.
- Delete `site/report.json` from `content-digest-check-a-body-with-digest-fields` and its `-from-an-agent` twin: nothing uses them since `reports/` replaced them. Any earlier, the website would show both recipes as untested until the next full verify run.

Not planned as recipes: Kerberos `--keytab`, DANE that passes, GraphQL, JSON-RPC, Connect, gRPC-Web and OpenAPI, and a Kafka login with a token (Surl does not offer it, Surl ADR-0105).

## Syslog and Memcached, in Surl and Curl

`Documentation/Planning/Protocols-In-Work/README.md` says where it stands and what comes next (ADR-0034).
