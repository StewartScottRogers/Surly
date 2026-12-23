<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## Re-pin to Surl v0.4.0-preview.30 (started 2026-12-23)

- **Where:** branch `verify-run/surl-30`, CI run 51435770224. Curl stays at v0.4.0-preview.30.
- **Left to do:** read the results, rerun macOS jobs that never got a machine, fix what broke, merge, push, check the website (`Re-pinning.md`, steps 7 to 9).
- `master` has Surl v0.4.0-preview.29. About 295 of its recipes show as partial, because macOS shards 1 and 3 of CI run 51335629744 never got a machine. This re-pin runs every shard again, so do not rerun those.

## Four TLS recipes wait for a Surl fix

`https-log-in-with-tls-srp`, `https-require-a-client-certificate` and their C# twins stay broken up to Surl v0.4.0-preview.30: its log no longer says why a TLS handshake failed. Reported in `Documentation/Bug-Reports/2026-12-22T1225-Surl-bug-report.md`. Re-pin when a release fixes it.

## Smaller things

- `coverage.py` finds no triplet of recipes for `ntlm` (ADR-0023): plan and write one.
- Replace the recipes' stand-in servers with Surl's new real ones, and update about 80 `recipe.yml` comments that name surl 0.1.18.
