<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ratelimit-pace-wait-for-a-rate-limit-to-reset-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14 and `Book/AI.md`, reading `recipe.yml`, `recipe.adoc`, `verified.yml`, `pace-the-quota.cs` and `mcp.json`, and the console twin's cases; after the fixes below, `lint.py` shows one finding for this recipe (finding 5), and `verify.py` passes all eight cases on Windows (2026-12-11, curl-mcp 0.4.0.0, surl-mcp 0.1.18, ModelContextProtocol.Core 2.4.0).

1. Truth (items 4, 5): case added. The Discussion said an agent facing an API that leaves `t` out "is better served by the `curl` tool". No case showed the `curl` tool pacing without `t`; only the console twin's `policy-window` case did, and the fixture's `/no-t` path was unused here. I added the case `policy-window-through-curl-tool` to `recipe.yml` (marked with a comment there), and the `paced-no-t` scenario to `pace-the-quota.cs` to run it. The scenario sends three `/no-t` requests in one `curl` tool call with `--ratelimit-pace`. It passes: all three get 200, the third in window 2. I rewrote the sentence to state that result. No existing case was changed.
2. Reader (item 14): fixed. Five Discussion paragraphs ran 66 to 84 words. I split each at its second idea: the fields' meaning from the API's description; the hold from its effect on the third request; the hold's scope from the three-call case; the agent's own pacing from the regular-expression limit; and the fixture from its per-query-string counting. One paragraph is 61 words, which is within "about" 60.
3. Reader (item 9): fixed. "URL" was used without being spelled out. It is now "Uniform Resource Locator (URL)" on first use.
4. Fitness (items 1 to 3, 11, 13): no change. The Problem is the reader's and searchable. The Solution is one `curl` tool call, and `-s` is explained as what keeps `standardOutput` to the bodies. The recipe says when to use `--retry` instead and links the console twin.
5. Reader (item 8), for the author: no change. See Also links `ratelimit-pace-wait-for-a-rate-limit-to-reset-in-csharp`, whose task (0452) is in `Factory/Tasks/Parked/`. Lint reports it as pointing at no recipe yet, and the site shows it as "to come". If 0452 stays parked, drop the line.
6. Machine (item 12): no change. The case ids and claims name the tool, option, status and exit code for each case. The claims are specific enough to port without the prose.
