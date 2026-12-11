<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: grpc-web-call-a-grpc-web-service-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, reading `recipe.yml`, `recipe.adoc`, `call-the-service.cs`, the `grpc-web-server.py` fixture and `verified.yml` (status verified, all five cases pass on Windows with curl-mcp 0.4.0.0, surl-mcp 0.1.18, ModelContextProtocol.Core 2.4.0, 2026-12-11; not re-run, since nothing in the specification changed). `lint.py` was re-run after the fixes below. No case was changed or added.

1. Fixed (item 5). "runs `curl` in the same process, exactly as the command line would": no case compares the tool with the console byte for byte; `what-is-sent` shows only what is sent. Removed "exactly".
2. Fixed (item 4). "here it is text", about `standardOutput` of the greeting: no case checks `isBase64`, and the program decodes either way. Removed the clause.
3. Fixed (item 10). "on a free port, which answers the address it bound in `bound_urls`" read as if the port answered. Now "on a free port, reads the address it bound from `bound_urls`". "before it calls the call a success" is now "before it counts the call a success".
4. Not fixed, minor (item 4). "`curl-mcp`'s `transfer` tool ... has no field for `--grpc-web`" has no case and no citation. It is a fact about the tool's schema, not about a transfer. A later revision should cite it (`curl-readme`, or the MCP server's documentation) or drop the sentence. It does not block, because the recipe's claims do not depend on it.
5. Note (item 8). The See Also link `<<grpc-web-call-a-grpc-web-service-in-csharp>>` points to a recipe not written yet. Lint reports it, and the site shows it as "to come". It is a pointer, not a prerequisite, so it stays.

The other items pass. The Problem is in the reader's words and the title finds it (items 1, 2, 11). `-sS`, `--data-binary`, `-i` and `--http2-prior-knowledge` each appear with what they do here, and `-i` and `--http2-prior-knowledge` are used only in the `surl` case that needs them (items 3, 6). The refusals have the reasons they are the default: the stand-in's grpc-status 3, and surl's grpc-status 12 because surl has no gRPC-Web service and no option to add one (item 7). Every acronym is spelled out on first use (item 9). The case ids and claims are exact enough to port (item 12). The last Discussion paragraph says when to use the gRPC, Connect and console recipes instead (item 13). Every Discussion paragraph is at most 52 words (item 14).
