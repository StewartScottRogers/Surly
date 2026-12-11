<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: otel-trace-transfers-with-opentelemetry-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 14), recipe.yml, recipe.adoc, trace-transfers.cs and verified.yml (verified 2026-12-11 on Windows, curl-mcp 0.4.0.0, surl-mcp 0.1.18, ModelContextProtocol.Core 2.4.0, all four cases pass). verify.py was not re-run: the recipe's cases did not change, and verified.yml is from today. lint.py reports nothing for this recipe after the fixes.

1. Fixed (item 5). "The span holds the full URL, query included" claimed a query is kept in the span, but no case fetches a URL with a query. It now reads "The span holds the URL in full, as `url.full`", which the solution case shows.
2. Fixed (item 5). "`curl` makes new ids for each transfer" claimed something about more than one transfer, and each case makes only one. It now reads "The ids are `curl`'s own, not given in advance", which is the reason the program prints their shape.
3. Item 1, no change. The Problem asks for each fetch to "join a trace", and the solution case gives each transfer a trace of its own. The join-the-agents-trace case and its two paragraphs cover joining the agent's own trace, so a reader with either reading is done.
4. Item 7, no change. The stand-in collector's 401 is explained ("as `surl` refuses any anonymous `POST`"), and the Discussion says no `surl` option makes it answer 200 (Surl request 2026-12-10T2320, item 2). That is a limit of the stand-in, not a refusal with a loosening option. The recipe says so openly instead of hiding it.
5. Items 6, 9, 10, 13 and 14 pass. Every option in `curl-options` (`--otel-endpoint`, `-H`, `-s`, `--no-progress-meter`) and both exit codes (0 and 7) are explained for this recipe. Every acronym is spelled out on first use (AI, MCP, SDK, W3C, OTLP, JSON, URL, HTTP). The voice contains no "simply", "just" or exclamation mark. The Discussion names the HAR recipe and the `get_exchanges` recipe for nearby problems. Every paragraph is at most 58 words. All the cross-references and bibliography keys resolve. No case was added or changed.
