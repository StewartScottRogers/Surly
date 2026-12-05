<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: s3-upload-a-large-object-in-parts-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, program.cs and verified.yml, and the pinned releases in .rel/p23 (surl and surl-mcp 0.1.16, Surl d865bc0e1; curl and curl-mcp 0.4.0-preview.8): `verify.py` on 2026-12-05 gave verified on windows, 3 of 3 cases pass, and `lint.py` gave 0 findings before the fixes below and after them.

## Findings
1. Fixed (rubric 8): the prose said "both hosts" without naming them. The Solution now names `surl-mcp` and `curl-mcp` and says which starts the bucket server.
2. Fixed (rubric 9): spelled out Model Context Protocol (MCP), Uniform Resource Locator (URL), identifier (ID), JavaScript Object Notation (JSON), Hypertext Transfer Protocol Secure (HTTPS) and Amazon Web Services (AWS) at first use in the prose.
3. Not changed, for the author: the program judges the completion by its status alone. The Amazon S3 API Reference for CompleteMultipartUpload says a `200 OK` answer can carry an error in its body, so against Amazon's service the program could print `complete: 200` for a failed upload. The claims about `surl` are unaffected. Satisfying it would mean the program also looks for `CompleteMultipartUploadResult` in the answer.
4. Not changed, minor: the program deletes any folder named `store` beside it before it starts, and leaves `work/` and the uploaded file behind. The Discussion says the program empties `store`; it does not mention what is left behind.
5. Not changed, minor (rubric 4): the exact figure for `--max-filesize 12M`, 12,582,912 bytes, and `0` for no limit have no case. Both are restated from `surl`'s documentation: `surl --manual` in 0.1.16, under LIMITS, says each limit is 0 for no limit and that M is a multiple of 1024.

No cases added or changed.
