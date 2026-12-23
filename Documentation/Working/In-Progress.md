<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## Re-pin to Surl v0.4.0-preview.29 and Curl v0.4.0-preview.30 (merged 2026-12-23)

- **State:** on `master` and published. CI run 51335629744 has every result but macOS shards 1 and 3, which never got a machine in four attempts, so about 295 recipes show as partial.
- **Left to do:**
  1. `gh run rerun 51335629744 --failed` until both shards have run. Then publish again with `gh workflow run book.yml`, and check the website.
  2. Four recipes are broken by a Surl fault: `https-log-in-with-tls-srp`, `https-require-a-client-certificate` and their C# twins. It is reported in `Documentation/Bug-Reports/2026-12-22T1225-Surl-bug-report.md`; re-pin when a release fixes it. On 2026-12-23 the author was waiting for the next Surl package on nuget.org, held up by GitHub's shortage of Macs. If it arrives first, skip step 1: the new re-pin runs every shard again.
- **Later:** replace the recipes' stand-in servers with Surl's new real ones, and update about 80 `recipe.yml` comments that name surl 0.1.18.
