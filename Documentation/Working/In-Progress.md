<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## Re-pin to Surl v0.4.0-preview.29 and Curl v0.4.0-preview.30 (started 2026-12-22)

- **Where:** branch `verify-run/surl-28-curl-29` (named for the releases it began with), commit d9d5c1de, CI run 51335629744.
- **State on 2026-12-23:** Linux and Windows are finished. The only broken recipes are `https-log-in-with-tls-srp`, `https-require-a-client-certificate` and their C# twins. The cause is a Surl fault, reported on the branch in `Documentation/Bug-Reports/2026-12-22T1225-Surl-bug-report.md`. macOS was still waiting for machines.
- **Left to do:**
  1. When the macOS jobs finish, rerun any that never got a machine, and fix anything new that broke.
  2. Merge, run `site.py`, push, check the website (`Re-pinning.md`, step 9).
  3. Tell whoever works on Surl about the report.
- **Later:** replace the recipes' stand-in servers with Surl's new real ones, and update about 80 `recipe.yml` comments that name surl 0.1.18.
