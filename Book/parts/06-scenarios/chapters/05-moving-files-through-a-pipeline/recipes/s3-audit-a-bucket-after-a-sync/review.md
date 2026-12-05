<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: s3-audit-a-bucket-after-a-sync

Verdict: send back

Checked against `REVIEW.md`, `recipe.yml`, `recipe.adoc`, `audit.cs`, `verified.yml` and a fresh `verify.py s3-audit-a-bucket-after-a-sync` on windows with the `.rel/p23` pins (surl-mcp 0.1.16, curl-mcp 0.4.0-preview.8): verified. Also against the `tools/list` descriptions and two probes of the pinned `surl-mcp`.

## Findings

1. **The audit reads only the first 100 children (rubric 1, 5).** `list_files` is paged: `limit` defaults to 100, at most 1000, with `after_name` and `has_more`. A probe with 101 objects in `reports` returned 100 entries and `has_more: true`. `audit.cs` ignores `has_more`, so on a larger bucket it reports later objects as missing and never sees later extras. The Discussion says the program "sees every object and its size at once", which is false. To satisfy: page until `has_more` is false, say so in the Discussion, remove "at once", and add a case that needs a second page (a small `limit` is enough).
2. **A nested key stops the audit (rubric 1, 5).** `list_files` lists one folder's children. For a key such as `reports/2026/n.csv` it returns `2026` with `kind: folder` and no `byte_count` (probed). `audit.cs` calls `GetProperty("byte_count")` on every entry, which throws on that one. To satisfy: walk folders and compare full keys, with a case holding a nested extra object; or limit the Problem and Discussion to a flat bucket, have the program report a folder as a finding, and add a case for that.
3. **A refusal with no case (rubric 4, 7).** "`--allow-uploads`, without which a signed put is refused" is not a case in `recipe.yml`. To satisfy: add a case that starts the server without it and shows the sync's exit code and the audit listing all three missing, and say why refusing writes is the default.
4. **`--list-directories` refusal lacks its reason (rubric 7).** The Discussion names the option and the `403` but not why listing is off by default. To satisfy: one sentence, for example that permission to read a known object is not permission to enumerate the bucket.
5. **Scope is not stated (rubric 1, 2).** The audit needs a `server_id` from `start_server`, so it works on a `surl` server the agent started, not on a bucket reached only over S3. The Problem does not say that. To satisfy: say it in the Problem, in the reader's words (a bucket on a test server the agent runs).
6. **Manifest wording (rubric 5).** The Solution calls the manifest "the `out` folder the sync copied from", but the program compares against the dictionary it wrote into `out`, and compares `expected.Length` (characters) with `byte_count` (bytes). They agree only for ASCII text. To satisfy: read the manifest from `out` as bytes, or say the manifest is the dictionary and the files are ASCII.

No case was added or changed. Finding 3's case needs a new program mode, so it goes to the author with findings 1 and 2.

## Minor fixes made in `recipe.adoc`

1. Spelled out Amazon Simple Storage Service (S3) on first use in the Problem.
2. Spelled out Uniform Resource Locator (URL).
3. Explained `-sS` on the sync call.
4. Added `-s`, and what it does, to the client listing command.
5. Spelled out FTP and SFTP in See Also.
