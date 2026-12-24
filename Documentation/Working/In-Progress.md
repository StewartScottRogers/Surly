<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## Protocol depth: 74 recipes for protocols covered thinly

Asked for by Stewart, 2026-12-24. Branch `protocol-depth`, with master merged in. All 74 recipes are written, and each was accepted by a reviewer who did not write it. They pass on Windows.

Still to do, in order:

1. Read CI run 51614999984 (started by hand on the branch, so the website does not use it) and fix what fails on Linux or macOS.
2. Push the branch as `verify-run/protocol-depth` for the run the website will use. Do this last: the website takes the newest pushed run with the same pins.
3. Show Stewart a sample to accept; log the answer in `Book/editorial/log.md`; merge to master.

Faults found on the way: `Documentation/Bug-Reports/2026-12-24T0844-Curl-bug-report.md` and `-Surl-bug-report.md`. When they are fixed, look again at `over-http3` in `ws-extended-connect-serve-websockets-over-http2`, `-k` in the `masque-serve-a-masque-proxy` recipes, and the two listed destinations in `ssh-jump-forward-to-an-inside-server`.

Not planned: Kerberos `--keytab`, DANE that passes, GraphQL, JSON-RPC, Connect, gRPC-Web and OpenAPI, and a Kafka login with a token (Surl does not offer it, Surl ADR-0105).

## The handout pitch

`Book/dist/pitch.*` is from 2026-12-13 and still says "Preview". A local `site.py` writes "0 of them verified" into it: run `verify_results.py --into-tree` and `build.py` first, then commit it.

## Smaller things

- Replace the recipes' stand-in servers with Surl's new real ones, and update about 80 `recipe.yml` comments that name surl 0.1.18.
- `imap-file-mail-into-a-folder` chains COPY, STORE and EXPUNGE with `--next`: if COPY fails, curl goes on and deletes the original. Weigh `--fail-early` there, as in the POP3 recipes (CREATE fails when the folder exists).
