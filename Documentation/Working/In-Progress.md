<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## Re-pin to Curl v0.4.0-preview.31

Branch `verify-run/curl-31` pins Curl v0.4.0-preview.31 (1aacee858f). Its CI run is 51559418101. Curl now requires a log inclusion proof in a Sigstore bundle; the three `sigstore-*` recipes have new test bundles, made by `Book/build/sigstore_log.py`, and pass on Windows. Twelve more recipes follow other changes in Curl; none is a fault of Curl.

Next: when the Curl run has results for every shard and nothing new is broken, merge the branch, delete this entry, push, check the website, and reply to Curl's release message.

## Protocol depth

Author's request, 2026-12-24: find the protocols not covered, or not deeply enough, plan the recipes and write them. Branch `protocol-depth`, on top of `verify-run/curl-31`. The plan is 74 rows in `Book/editorial/plan.yml`, batches `depth-a` to `depth-h`: 24 tasks on three surfaces, and two twins that complete the `ntlm` triplet. The gap: recipes written before Surl had its own OAuth 2.0, DPoP, Privacy Pass, Oblivious HTTP and DNS, MASQUE, WireGuard, WebDAV, OTLP, event-stream and resumable-upload servers use hand-written stand-ins, so about 50 Surl options appeared in no recipe.

Next: eight writers, one per batch, are writing them (started 2026-12-24). Then: a reviewer who did not write each recipe, the whole build, lint and site, a CI run on `verify-run/protocol-depth`, and the author's sample review. `plan.py scaffold` marked every row `drafted`, so that says nothing: a recipe is written when its folder is on the branch, and reviewed when its `review.md` says it is an independent review.

For the bug reports, both reproduced: Curl writes the `--oauth2-pkce` sign-in address to the real standard error, not to the `--stderr` file; Surl's `/.well-known/openid-configuration` leaves `refresh_token` out of `grant_types_supported`.

Not planned, and why: a Kafka login with a token, because Surl offers no OAUTHBEARER there (Surl ADR-0105); Kerberos (`--keytab`) needs a key distribution centre; a passing DANE check needs a zone signed from the real root; GraphQL, JSON-RPC, Connect, gRPC-Web and OpenAPI have no Surl server.

## The handout pitch

`Book/dist/pitch.*` is from 2026-12-13 and still says "Preview". A local `site.py` writes "0 of them verified" into it: run `verify_results.py --into-tree` and `build.py` first, then commit it.

## Smaller things

- Replace the recipes' stand-in servers with Surl's new real ones, and update about 80 `recipe.yml` comments that name surl 0.1.18.
- `imap-file-mail-into-a-folder` chains COPY, STORE and EXPUNGE with `--next`: if COPY fails, curl goes on and deletes the original. Weigh `--fail-early` there, as in the POP3 recipes (CREATE fails when the folder exists).
