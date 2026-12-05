<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-tell-transient-from-permanent-errors-from-an-agent

Verdict: accept with fixes

Checked against: Book/REVIEW.md; `recipe.yml`, `recipe.adoc`, `retry-policy.cs`, `mcp.json`, `verified.yml`; `python3 Book/build/lint.py` (0 findings), `verify.py` of this recipe with the `.rel/p23` programs (surl-mcp 0.1.16, curl-mcp 0.4.0.0, ModelContextProtocol.Core 2.4.0, windows, 2026-12-05: verified, 13 of 13 cases) and `build.py`; the `--retry` entry of that `curl --manual`.

## Findings

1. Fixed: the Discussion's list of HTTP statuses `curl` treats as transient left out `522` and `524`, which the manual of the verified `curl` includes. Added both. The citation of `rfc9110` came off that sentence, since the list is `curl`'s own.
2. Fixed, cases added: the Discussion said the `403` is asked for three times under `--retry-all-errors`, with no case. Added `retry-all-errors-403`.
3. Fixed, case added: the Discussion said the agent's own `transfer` loop gets the same results as the `curl` tool, but only the `503` result and the request counts had cases. Added `transfer-loop-statuses`.
4. Fixed: "every other `surl-mcp` tool takes" `server_id` is not true of every tool (`list_servers` takes no arguments). It now says the later calls pass it back.
5. Fixed: "retries only the transient statuses" read as `curl`'s list, but the program's list has no `522` or `524`. The Discussion now names the six it retries.
6. Fixed: the `title` in `recipe.yml` was the same as the console recipe's, so the index could not tell them apart by title. Added "from an Agent", matching the heading.
7. Not changed: no case measures the one-second wait, checks the body of the file that "arrives", or covers the transient statuses other than `500` and `503`. The first two rest on the program's code, the last on the citation.
8. Not changed, note for a port: the request counts depend on each scenario running against a fresh server, which the program starts on every run.

No existing case was changed.
