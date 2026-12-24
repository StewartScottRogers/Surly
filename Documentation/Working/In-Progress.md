<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## Re-pin to Surl v0.4.0-preview.31, or finish v0.4.0-preview.30 first

State on 2026-12-23, 17:30 (UTC-7). `master` and the website have Surl v0.4.0-preview.29 and Curl v0.4.0-preview.30: 879 of 1,178 recipes verified, 295 partial, 4 broken.

- **v0.4.0-preview.30:** branch `verify-run/surl-30`, CI run 51435770224. Every shard has results except macOS shard 7, which waits for a machine. Only the four TLS recipes below are broken. The recipes of shard 7 passed on macOS with the same pins in the cancelled run 51423600570, those four aside.
- **v0.4.0-preview.31** (376532ed5) fixes the TLS log. It is released on GitHub, but on 2026-12-23 it was not on nuget.org yet: that waits for Surl's Apple silicon build. With the release's own package, `https-log-in-with-tls-srp` and `https-require-a-client-certificate` pass on Windows. Their C# twins are not tried yet.

Next:

1. Look whether nuget.org has `Surly.Surl.Console`, `Surly.Surl.Api` and `Surly.Surl.Mcp` 0.4.0-preview.31.
2. If it has: skip the merge of preview.30, and re-pin to preview.31 on a new branch made from `verify-run/surl-30`, which has a recipe fix `master` lacks (`Re-pinning.md`).
3. If not: `gh run view 51435770224`. When shard 7 has run and broke nothing new, merge `verify-run/surl-30`, push and check the website. If it got no machine, `gh run rerun 51435770224 --failed`. No watcher is running.

## Four TLS recipes

`https-log-in-with-tls-srp`, `https-require-a-client-certificate` and their C# twins are broken with Surl v0.4.0-preview.28 to .30, whose log does not say why a TLS handshake failed. Reported in `Documentation/Bug-Reports/2026-12-22T1225-Surl-bug-report.md`; the re-pin to preview.31 settles it.

## Smaller things

- `coverage.py` finds no triplet of recipes for `ntlm` (ADR-0023): plan and write one.
- Replace the recipes' stand-in servers with Surl's new real ones, and update about 80 `recipe.yml` comments that name surl 0.1.18.
