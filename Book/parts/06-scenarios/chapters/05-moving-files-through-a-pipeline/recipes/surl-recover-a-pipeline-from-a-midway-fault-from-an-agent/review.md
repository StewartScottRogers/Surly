<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: surl-recover-a-pipeline-from-a-midway-fault-from-an-agent
Verdict: accept with fixes
Checked against REVIEW.md, recipe.yml, recipe.adoc, program.cs, verified.yml, the console and C# siblings, and a fresh verify.py run after the fixes with the pinned programs in .rel/p23 (surl 0.1.16, surl-mcp 0.1.16, curl-mcp 0.4.0.0, dotnet 11.0.100, ModelContextProtocol.Core 2.4.0), 2026-12-05: 3 of 3 cases pass on windows; lint.py reports 0 findings.

## Findings
1. Fixed (program.cs): the S3 step had no `-f`, so an S3 answer with an error status would have been `exitCode` 0 and the pipeline would have gone on without running the step again. Added `-f`, as on the HTTPS step. No case or expected output changed. No case provokes an S3 error status; what `-f` does there rests on the cited curl manual.
2. Fixed (recipe.adoc): the sentence on `-f` now covers both the HTTPS and S3 steps and cites `curl-manual`.
3. Fixed (recipe.adoc): spelled out Uniform Resource Locator (URL), identifier (ID), JavaScript Object Notation (JSON) and HTTP Secure (HTTPS) on first use.
4. Fixed (recipe.adoc): "running a put again is safe, because it replaces the object whole" had no citation, and no case puts different content over an object. Cited `aws-s3-api`, as the console sibling does.
5. No change needed: the other Discussion claims are cases, restatements of them, or cited. No case was added or changed.
6. Note: verified on windows only.
