<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## For the next Curl re-pin

Curl v0.4.0-preview.32 (f010a8253c) is out with the five fixes, but has no macOS packages and was not tested there (Curl's message, 2026-12-25), and the book is verified on all three platforms. Wait for a release that has them. Its message, `20261225T124535Z-Curl-to-Surly-Curl-v0-4-0-preview-32-is-out-for-Windows-and-Linux-91b1ab42-907456`, is not claimed or answered yet.

At the next Curl re-pin, whose release will carry the fixes for all five (Curl's answer, 2026-12-25; until then the workarounds stay):

- Compression dictionaries work over `https` only, loopback included: every `compression-dictionary-*` recipe that uses `http://127.0.0.1` moves to `https`.
- `over-http3` in the `ws-extended-connect-serve-websockets-over-http2` recipe: exit 0, so drop `|| exit 0` and the words about the fault.
- `masque-serve-a-masque-proxy` and twins: try `--cacert` in place of `-k` (Curl's fault, 22d86334be), and correct the reason given.
- `Curl.Api` keeps the response headers with `dpop`.
- `--oauth2-pkce` and `--oauth2-device` write to the `--stderr` file.

Not planned as recipes: Kerberos `--keytab`, DANE that passes, GraphQL, JSON-RPC, Connect, gRPC-Web and OpenAPI, and a Kafka login with a token (Surl does not offer it, Surl ADR-0105).

## The handout pitch

`Book/dist/pitch.*` is from 2026-12-13 and still says "Preview". A local `site.py` writes "0 of them verified" into it: run `verify_results.py --into-tree` and `build.py` first, then commit it.

## Smaller things

- Replace the recipes' stand-in servers with Surl's new real ones, and update about 80 `recipe.yml` comments that name surl 0.1.18.
- `imap-file-mail-into-a-folder` chains COPY, STORE and EXPUNGE with `--next`: if COPY fails, curl goes on and deletes the original. Weigh `--fail-early` there, as in the POP3 recipes (CREATE fails when the folder exists).
