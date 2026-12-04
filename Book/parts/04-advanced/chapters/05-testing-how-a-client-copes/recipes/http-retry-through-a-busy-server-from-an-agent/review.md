<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-retry-through-a-busy-server-from-an-agent
Verdict: accept with fixes

Checked against `recipe.yml`, `recipe.adoc`, `busy.cs`, `verified.yml`, `Book/REVIEW.md`, the `--retry` entry of the pinned `curl --manual`, and a fresh `verify.py` run on Windows with the `.rel/p23` pins (Surl release v0.1.16, Curl release v0.4.0-preview.8, ModelContextProtocol.Core 2.4.0), 2026-12-04: 4 of 4 cases pass.

## Findings

All fixed by the reviewer in `recipe.adoc`. No case was added or changed.

1. Rubric 8: the Discussion did not say where the two hosts are found or what `mcp.json` is for. Added "from `PATH`" and a clause saying `mcp.json` is the same configuration for an agent's own client.
2. Rubric 9: "URL" was not spelled out on first use. Now "Uniform Resource Locator (URL)".
3. Rubric 9: "ID" was an unexplained abbreviation. Now "identifier".
4. Rubric 5: "The rule is added after the server started, so nothing else had a chance to spend it" did not follow, since a client could ask after the rule is added. Replaced with what the program does: it does not ask for `/report.txt` between adding the rule and the timed fetch.
