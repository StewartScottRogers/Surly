<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-tune-a-retry-policy-by-experiment
Verdict: accept with fixes

Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, tune.cs, verified.yml, a fresh `verify.py` run on the .rel/p23 pins (surl-mcp 0.1.16, curl-mcp 0.4.0-preview.8; verified on windows), `surl --help testing`, the curl manual text for `--max-time`, `--retry` and `--retry-delay`, and one timing run of the pinned `curl` against `surl --fault delay;ms=3000`.

## Findings
1. Fixed: the Discussion said `--max-time 30` bounds the whole call. It bounds each attempt; the manual says the counter is reset at each retry. With `--max-time 1 --retry 2 --retry-delay 1` against a 3 s delay, the pinned `curl` timed out three times and took about 5.4 s. The sentence now says so and cites curl-manual. The timing run is not a case; none was added.
2. Fixed: Model Context Protocol (MCP) was never spelled out, and the prose did not say which hosts the tools belong to, so the recipe did not read alone. One sentence added at the head of the Discussion.
3. Fixed: Uniform Resource Locator (URL) spelled out on first use in the Discussion.
4. No cases added or changed. No timing is claimed by any case: "at most 3 s of waiting" is retries times delay, and the prose limits the sweep to an outage that counts requests.
