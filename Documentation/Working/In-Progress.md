<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## Re-pin to Surl v0.4.0-preview.32

State on 2026-12-24. `master` and the website have Surl v0.4.0-preview.30 and Curl v0.4.0-preview.30: 1,174 of 1,178 recipes verified, the four TLS recipes below broken.

Branch `verify-run/surl-32` pins preview.32 (0e5e7df753), which has the code of preview.31; preview.31 never reached nuget.org. CI run 51496332047 passed every shard but macOS shard 5, which got no machine and was rerun. Nothing is broken, the four TLS recipes included.

Next: when shard 5 has passed (`gh run rerun 51496332047 --failed` if it got no machine again), merge the branch, delete this entry and the next, push, check the website, and reply to Surl's release message.

## Re-pin to Curl v0.4.0-preview.31

Branch `verify-run/curl-31` stands on `verify-run/surl-32` and also pins Curl v0.4.0-preview.31 (1aacee858f). Its CI run is 51559418101. Curl now requires a log inclusion proof in a Sigstore bundle; the three `sigstore-*` recipes have new test bundles, made by `Book/build/sigstore_log.py`, and pass on Windows. Twelve more recipes follow other changes in Curl; none is a fault of Curl.

Next: merge `verify-run/surl-32` first, as above. When the Curl run has results for every shard and nothing new is broken, merge this branch too, delete this entry, push, check the website, and reply to Curl's release message.

## The handout pitch

`Book/dist/pitch.*` is from 2026-12-13 and still says "Preview". A local `site.py` writes "0 of them verified" into it: run `verify_results.py --into-tree` and `build.py` first, then commit it.

## Four TLS recipes

`https-log-in-with-tls-srp`, `https-require-a-client-certificate` and their C# twins are broken with Surl v0.4.0-preview.28 to .30, whose log does not say why a TLS handshake failed. Reported in `Documentation/Bug-Reports/2026-12-22T1225-Surl-bug-report.md`; the re-pin to preview.31 settles it.

## Smaller things

- `coverage.py` finds no triplet of recipes for `ntlm` (ADR-0023): plan and write one.
- Replace the recipes' stand-in servers with Surl's new real ones, and update about 80 `recipe.yml` comments that name surl 0.1.18.
- `imap-file-mail-into-a-folder` chains COPY, STORE and EXPUNGE with `--next`: if COPY fails, curl goes on and deletes the original. Weigh `--fail-early` there, as in the POP3 recipes (CREATE fails when the folder exists).
