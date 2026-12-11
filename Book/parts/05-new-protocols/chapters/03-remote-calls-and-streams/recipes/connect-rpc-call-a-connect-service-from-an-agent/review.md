<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: connect-rpc-call-a-connect-service-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, reading `recipe.yml`, `recipe.adoc`, `call-the-service.cs`, `mcp.json` and `verified.yml` (all six cases `pass` on Windows, 2026-12-11, curl-mcp 0.4.0.0, surl-mcp 0.1.18, ModelContextProtocol.Core 2.4.0). `lint.py` was run for this recipe; `verify.py` was not re-run, since `verified.yml` is from today and nothing a case depends on has changed since.

1. Item 5, fixed. The paragraph on the stream with no end-of-stream message said "so an agent never takes a cut-off stream for a whole one". The case `stream-without-end` proves one cut-off stream answers exit code 8; "never" claims more. Now reads "so the agent does not take the cut-off stream for a whole one".

2. Item 4, no change. "A unary error comes back with an HTTP error status, `400` here" and "A failed stream comes back with the status `200`" are not shown by any case's output; they restate what the fixture `connect-server.py` sends, which the prose names as a stand-in. Acceptable as a description of the fixture; a future revision could have `call-the-service.cs` print the status (for example with `-w '%{http_code}'`) so the cases prove it.

3. Item 8, no change. The See Also and lint point to `connect-rpc-call-a-connect-service-in-csharp`, which is not written yet. `site.py` shows it as a planned title marked to come, so it is a pointer, not a prerequisite. It resolves when the C# twin is written.

4. Items 1, 3, 6, 7. The Solution does what the Problem asks: one unary and one streaming call, replies read a line at a time, errors told apart. Every option used (`--connect-rpc`, `-d`, `-s`, `-S`, `-f`, `-o`) is explained for what it does here. `-f` and `-o` appear only in the `surl` case and are explained there. The `surl` refusal (`401`, a `POST` taken as a write that needs a login) says why it is the default; no loosening option applies, since surl has no Connect server, and the recipe says so.

5. Items 2, 9 to 14. The Problem is in the reader's words and names the method kinds a search would use. Acronyms (AI, RPC, MCP, SDK, HTTP, JSON) are spelled out on first use. The voice is plain, with no exclamation marks, "simply" or "just". Case ids and claims are specific enough to port. When-not-to is covered: gRPC services, the console recipe for calls by hand, and the JSON-only, uncompressed limit. Every Discussion paragraph holds one idea and stays under 60 words.
