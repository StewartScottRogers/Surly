<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## Protocol depth: 74 recipes for protocols covered thinly

Asked for by Stewart, 2026-12-24. Branch `protocol-depth`, with master merged in. All 74 recipes are written, and each was accepted by a reviewer who did not write it. They pass on Windows.

The final CI run, 51625725312 on `verify-run/protocol-depth`, passed all 24 jobs: 1,252 recipes verified on Windows, Linux and macOS.

Waiting for Stewart to accept (a sample of five was given on 2026-12-24). Then log the answer in `Book/editorial/log.md`, merge `protocol-depth` to master and push; the website publishes itself.

Faults found on the way: `Documentation/Bug-Reports/2026-12-24T0844-Curl-bug-report.md` and `-Surl-bug-report.md`. When they are fixed, look again at `over-http3` in `ws-extended-connect-serve-websockets-over-http2`, `-k` in the `masque-serve-a-masque-proxy` recipes, and the two listed destinations in `ssh-jump-forward-to-an-inside-server`.

The re-pin to Surl v0.4.0-preview.33 is commits 14c5988b and 0596ad7f on `verify-run/surl-33`, on top of `protocol-depth`; CI run 51706993972. Three recipes changed: `ssh-jump-forward-to-an-inside-server` for a new log line, and the two programs of `s3-sync-a-folder-to-a-bucket`, which counted the metadata change of a put. When the run is green and Stewart has accepted the recipes, merge that branch in place of `protocol-depth`, and answer Surl's claimed message `20261225T010602Z-Surl-to-Surly-Surl-v0-4-0-preview-33-is-out-with-the-fixes-for-your-prev-2e3ef976-575132`. If the acceptance has to wait, cherry-pick both to master without the new recipes and run CI on that.

At the next Curl re-pin, whose release will carry the fixes for all five (Curl's answer, 2026-12-25; until then the workarounds stay):

- Compression dictionaries work over `https` only, loopback included: every `compression-dictionary-*` recipe that uses `http://127.0.0.1` moves to `https`.
- `over-http3` in the `ws-extended-connect-serve-websockets-over-http2` recipe: exit 0, so drop `|| exit 0` and the words about the fault.
- `masque-serve-a-masque-proxy` and twins: try `--cacert` in place of `-k` (Curl's fault, 22d86334be), and correct the reason given.
- `Curl.Api` keeps the response headers with `dpop`.
- `--oauth2-pkce` and `--oauth2-device` write to the `--stderr` file.

Not planned: Kerberos `--keytab`, DANE that passes, GraphQL, JSON-RPC, Connect, gRPC-Web and OpenAPI, and a Kafka login with a token (Surl does not offer it, Surl ADR-0105).

## The handout pitch

`Book/dist/pitch.*` is from 2026-12-13 and still says "Preview". A local `site.py` writes "0 of them verified" into it: run `verify_results.py --into-tree` and `build.py` first, then commit it.

## Smaller things

- Replace the recipes' stand-in servers with Surl's new real ones, and update about 80 `recipe.yml` comments that name surl 0.1.18.
- `imap-file-mail-into-a-folder` chains COPY, STORE and EXPUNGE with `--next`: if COPY fails, curl goes on and deletes the original. Weigh `--fail-early` there, as in the POP3 recipes (CREATE fails when the folder exists).
