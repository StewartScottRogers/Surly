<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-upload-and-fetch-over-http-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, share.cs and verified.yml, with the pins in .rel/p23 (Surl v0.1.16, surl-mcp 0.1.16, Curl v0.4.0-preview.8, curl-mcp from the same release, ModelContextProtocol.Core 2.4.0) on windows, 2026-12-03: after the fixes lint.py reports 0 findings, verify.py passes all 8 cases and build.py --only renders the page.

## Findings
1. Missing cases, added: `http-put-uploads-off` (HTTP `PUT` answered 405) and `http-put-anonymous-refused` (answered 401). The Discussion said the `PUT` was accepted only because of `--allow-anonymous` and `--allow-uploads`, and only the FTP refusals had cases. share.cs gained the modes `put-uploads-off` and `put-no-login` and their header lines. The six earlier cases are unchanged. Fixed.
2. The Discussion now states both HTTP refusals, and that `curl` exits 0 with no tool error for them, so the status has to be read. "Each refusal is a `curl` exit code" became "Each FTP refusal". "Accepted only because of" became "needs both". Fixed.
3. Claims with no case removed: the `550` reply to the refused upload (the case checks exit 25 only), "nothing is copied", and "in-process". "With no client at all" became "with no `curl` transfer", since `read_file` is itself a call from the MCP client. Fixed.
4. `-o`, `-s`, `SURL_MCP_ROOT` and `CURL_MCP_ROOT` were used and not explained; "URL" was not spelled out on first use; the refusal defaults had no reason given. Fixed.
5. share.cs seeded a `hello.txt` through `files` that no case or sentence used. Removed from `start_server`. Fixed.
6. For the author, not changed: the title "Uploading over FTP, Fetching over HTTP" leaves two protocol acronyms unexpanded, against the title row in Factory/Policy/Defaults.md. The title is in recipe.yml and the heading of recipe.adoc.
