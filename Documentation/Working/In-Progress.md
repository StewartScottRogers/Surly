<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## Re-pin to Curl v0.4.0-preview.31

Branch `verify-run/curl-31` pins Curl v0.4.0-preview.31 (1aacee858f). Its CI run is 51559418101. Curl now requires a log inclusion proof in a Sigstore bundle; the three `sigstore-*` recipes have new test bundles, made by `Book/build/sigstore_log.py`, and pass on Windows. Twelve more recipes follow other changes in Curl; none is a fault of Curl.

Next: when the Curl run has results for every shard and nothing new is broken, merge the branch, delete this entry, push, check the website, and reply to Curl's release message.

## The handout pitch

`Book/dist/pitch.*` is from 2026-12-13 and still says "Preview". A local `site.py` writes "0 of them verified" into it: run `verify_results.py --into-tree` and `build.py` first, then commit it.

## Smaller things

- `coverage.py` finds no triplet of recipes for `ntlm` (ADR-0023): plan and write one.
- Replace the recipes' stand-in servers with Surl's new real ones, and update about 80 `recipe.yml` comments that name surl 0.1.18.
- `imap-file-mail-into-a-folder` chains COPY, STORE and EXPUNGE with `--next`: if COPY fails, curl goes on and deletes the original. Weigh `--fail-early` there, as in the POP3 recipes (CREATE fails when the folder exists).
