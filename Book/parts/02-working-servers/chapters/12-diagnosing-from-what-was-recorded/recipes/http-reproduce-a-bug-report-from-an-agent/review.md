<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-reproduce-a-bug-report-from-an-agent
Verdict: accept with fixes
Checked against REVIEW.md, recipe.yml, recipe.adoc, reproduce.cs and verified.yml; `verify.py` re-run on 2026-12-04 on windows with the `.rel/p23` pins (surl-mcp 0.1.16, curl-mcp 0.4.0.0, ModelContextProtocol.Core 2.4.0): 3 of 3 cases pass; `lint.py`: 0 findings.
## Findings
1. Fixed (rubric 8 and 9): the Discussion never named `surl-mcp` or `curl-mcp`, or said what serves `start_server`, `get_exchanges` and the `curl` tool. Added an opening paragraph naming both and spelling out Model Context Protocol and Software Development Kit.
2. Fixed (rubric 9): spelled out Uniform Resource Locator and Hypertext Transfer Protocol on first use in the Discussion.
3. Fixed (rubric 5): "confirm the same answer" rests on a comparison of status codes only, and the replay carries no request body. The Discussion now says both; both are read from reproduce.cs.
4. Fixed (rubric 5): "A replay proves something only when the answer depends on the request alone" claimed more than the cases show, since a failed replay is itself a finding. Now: "A replay reproduces an answer that the request and the served files decide."
5. Not changed: `-X` for a method other than `GET` is in the program and in `curl-options`, but no case sends such a method. A future case could cover it.
6. Not changed: the program drops one header at a time, so it would name no cause if two headers each produced the same status on their own. Only `Range` matters in the case here.
7. Not changed (cases are the author's): the `same-request` claim reads awkwardly. "Equal to the reported one line for line but for Host: the user agent, Accept and both of the app's own headers, in the same order" would say it better.
No case added.
