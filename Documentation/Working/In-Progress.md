<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## Re-pin to Surl v0.4.0-preview.35

Commit b0277a21 on `verify-run/surl-35`, on top of master; CI run 51777341572. On 2026-12-25, after four attempts, everything has passed except macOS parts 1, 5, 7 and 8, which never started: GitHub had no free macOS runners. Rerun only those with `gh run rerun 51777341572 --failed`. When it is green, merge to master, push, check the website, and answer Surl's claimed message `20261225T104520Z-Surl-to-Surly-Surl-v0-4-0-preview-35-is-out-there-is-no-preview-34-relea-2e3ef976-846156`. Never pin preview.34: it has a tag but no release.

## For the next Curl re-pin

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
