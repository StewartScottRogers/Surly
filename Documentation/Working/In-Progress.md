<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## Re-pin to Surl v0.4.0-preview.31

State on 2026-12-23, 19:15 (UTC-7). `master` has Surl v0.4.0-preview.30 and Curl v0.4.0-preview.30. CI run 51435770224 has results for every shard; only the four TLS recipes below are broken.

v0.4.0-preview.31 (376532ed5) fixes the TLS log. It is released on GitHub, but on 2026-12-23 it was not on nuget.org yet: that waits for Surl's Apple silicon build. With the release's own package, `https-log-in-with-tls-srp` and `https-require-a-client-certificate` pass on Windows. Their C# twins are not tried yet.

Next: when nuget.org has `Surly.Surl.Console`, `Surly.Surl.Api` and `Surly.Surl.Mcp` 0.4.0-preview.31, re-pin on a new branch made from `master` (`Re-pinning.md`).

## The handout pitch

`Book/dist/pitch.*` is from 2026-12-13 and still says "Preview". A local `site.py` writes "0 of them verified" into it: run `verify_results.py --into-tree` and `build.py` first, then commit it.

## Four TLS recipes

`https-log-in-with-tls-srp`, `https-require-a-client-certificate` and their C# twins are broken with Surl v0.4.0-preview.28 to .30, whose log does not say why a TLS handshake failed. Reported in `Documentation/Bug-Reports/2026-12-22T1225-Surl-bug-report.md`; the re-pin to preview.31 settles it.

## Smaller things

- `coverage.py` finds no triplet of recipes for `ntlm` (ADR-0023): plan and write one.
- Replace the recipes' stand-in servers with Surl's new real ones, and update about 80 `recipe.yml` comments that name surl 0.1.18.
