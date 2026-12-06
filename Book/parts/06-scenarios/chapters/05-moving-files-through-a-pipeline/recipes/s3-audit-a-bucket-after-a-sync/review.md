<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: s3-audit-a-bucket-after-a-sync

Verdict: accept with fixes

Checked against `REVIEW.md`, `recipe.yml`, `recipe.adoc`, `audit.cs` and `verified.yml`, and a fresh `verify.py s3-audit-a-bucket-after-a-sync` with the `.rel/p26` pins (surl-mcp 0.1.16, curl-mcp 0.4.0-preview.11): verified, all ten cases pass. Cross-references and bibliography keys exist.

## Findings

1. **Fitness (1-3).** The Problem is the reader's, scoped to a `surl` server the agent started, and the title and first sentence would be found by a search for auditing a bucket after a sync. The Solution is the plain route: one `curl` call, `list_files`, `read_file` only where sizes agree. No option exists only to pass a test.
2. **Truth (4-7).** Each Discussion claim maps to a case: `solution`, `drift`, `clean`, `resized`, `partial-sync`, `client-view`, `paged`, `nested`, `read-only`, `no-listing`. Both refusals (`--allow-uploads`, `--list-directories`) give the reason for the default and name the option that loosens it. Every option used is explained as used here.
3. **Reader and machine (8-12).** Acronyms are spelled out on first use; no exclamation marks, "just" or "simply". The case ids and claims are specific enough to port from.
4. **Remaining nit, not changed.** "An audit that read only the first page of a larger bucket would call the unread objects missing" is reasoning from the `paged` case, not a case of its own. It is a plain consequence of the program's logic and I left it.

## Minor fixes made in `recipe.adoc`

1. "S3 is Transport Layer Security (TLS) from the first byte" had no case. Now: "the S3 listener here is Transport Layer Security (TLS), so the client needs the certificate", which the solution proves.
2. "which every other `surl-mcp` tool takes" claimed more than the recipe shows. Now: "which the other `surl-mcp` tools used here take".

No case was added or changed.
