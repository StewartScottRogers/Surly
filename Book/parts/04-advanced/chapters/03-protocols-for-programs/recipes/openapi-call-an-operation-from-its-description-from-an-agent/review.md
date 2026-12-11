<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: openapi-call-an-operation-from-its-description-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, reading `recipe.yml`, `recipe.adoc`, `verified.yml` (all eight cases `pass` on Windows, 2026-12-11, curl-mcp 0.4.0.0, surl-mcp 0.1.18, ModelContextProtocol.Core 2.4.0) and `call-the-operation.cs`; verify was not re-run, since only prose changed. No case was changed or added.

1. Item 5, fixed. "`curl-mcp` checks every path in `args` before `curl` runs" said more than the `outside-the-root` case proves, which tests the `--openapi` path alone. It now reads "checks the paths in `args`".
2. Item 7, fixed. The `401` from `surl` was explained (a `POST` is a write, and a write wants a login) but no loosening was named. The paragraph now points to <<http-accept-uploads-from-an-agent>>, as the console twin points to <<http-accept-uploads>>.
3. Items 3 and 4, fixed in the prose, left in the program. "`-o refused.txt` writes the refusal page to a file" is claimed by no case: `surl-refuses-the-post` checks only that `standardOutput` is empty, and with `-f` `curl` may write no body at all. The sentence now says `-o` sends any response body to a file rather than to `standardOutput`, which the case shows empty. The author may judge `-o` unneeded beside `-f` and drop it from the program and `curl-options`, which would change the case's command, so this reviewer has not.
4. Item 8, no change. The See Also link to <<openapi-call-an-operation-from-its-description-in-csharp>> points at a recipe not written yet (lint flags it; task 0440 plans it). The site shows it as to come, so it is a pointer, not a prerequisite.
5. Items 1, 2, 6, 9 to 14: no findings. The Solution solves the Problem as stated; every option used (`--openapi`, `--operation`, `--openapi-server`, `-s`, `-S`, `-f`, `-o`, `--directory`) is explained where it is used; every acronym (AI, API, MCP, SDK, JSON, HTTP, URL, JSON-RPC) is spelled out on first use; the voice is plain with no banned words; paragraphs stay under about 60 words; and the last Discussion paragraph says when to use JSON-RPC or the console recipe instead.
