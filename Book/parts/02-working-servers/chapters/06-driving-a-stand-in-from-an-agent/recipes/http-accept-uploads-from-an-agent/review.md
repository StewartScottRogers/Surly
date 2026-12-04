<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-accept-uploads-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `uploads.cs` and `verified.yml`, with the pins in `.rel/p23` (surl-mcp 0.1.16, curl-mcp 0.4.0-preview.8, ModelContextProtocol.Core 2.4.0): after the fixes, `verify.py` passes all 10 cases on windows, 2026-12-03, and `lint.py` reports 0 findings.

## Findings

1. Fixed. The `refused` case claims that none of its four refused uploads stores anything, but its program reads only `/anon.txt`. Added case `refused-unstored` (program mode `unstored`): `read_file` finds nothing at `/nowhere/notes.txt`, `/w.txt` and `/b.txt`.
2. Fixed. "`curl` exits `0`" and Basic being refused "unchecked" had no case. The same added case prints `curl`'s exit code for the missing-folder, wrong-password and Basic uploads, and shows that Basic with a wrong password is also `403`. The exit code of the no-login upload is not printed.
3. Fixed. That a second upload "replaces the file" rested on a `204` after sending identical text. Added case `replaced-content` (mode `overwrite`): different text is sent the second time, and `read_file` finds it.
4. Fixed (rubric 7). The Basic refusal did not name the option that loosens it. Added case `plaintext-auth` (mode `plaintext`) and two sentences on `--allow-plaintext-auth`: right password `201`, wrong password `401`.
5. Fixed (rubric 3). `uploads.cs` seeded `hello.txt` through `files`, which no case used. Removed it, and the sentence about `files`.
6. Fixed. "`server_id`, which every other `surl-mcp` tool takes" is too wide (`list_servers` is one of the tools). It now names `read_file` and `get_events`.
7. Fixed (rubric 5). "`content_type`, which comes from the extension" now says only that it is `text/plain` for a `.txt` name. "`surl` creates no folders" now speaks of the upload's missing folder only.
8. Fixed (rubric 6 and 8). The Discussion now explains `listen_urls` with port `0`, `-s`, `-o put.out`, `bound_urls`, and that the program needs `surl-mcp` and `curl-mcp` on the path, confined by `SURL_MCP_ROOT` and `CURL_MCP_ROOT`.
9. Left. "Because no login can succeed" (case `no-account`) is a reason the case does not exercise: its upload sends no login. A case that sends a login to a server with no account would prove it. The claim is in an existing case, so it was not changed.

## Minor fixes made

- `recipe.yml`: added cases `refused-unstored`, `replaced-content` and `plaintext-auth`. No existing case changed.
- `uploads.cs`: added modes `unstored`, `overwrite` and `plaintext`, with their header comment lines; `Put` can print the exit code; removed the unused `files` seed. The output of the existing cases is unchanged.
- `recipe.adoc`: the Discussion edits in findings 4 to 8.
- `verified.yml` and the generated blocks were rewritten by `verify.py` and `build.py`, not by hand.
