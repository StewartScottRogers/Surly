<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-find-the-fault-that-broke-a-run
Verdict: accept with fixes
Checked against Book/REVIEW.md (items 1 to 12), by reading recipe.yml, recipe.adoc, find-fault.cs and verified.yml; verified.yml (2026-12-05: surl-mcp 0.1.16, curl-mcp 0.4.0.0, ModelContextProtocol.Core 2.4.0, dotnet 11.0.100) shows 3 of 3 cases passing on windows. I did not re-run verify.py.

## Findings
1. Fixed (minor, item 9): the Discussion used "ID" in "each exchange's ID" without spelling it out. It now reads "identifier (ID)" on first use. No case or claim changed.
2. Fitness (items 1 to 3): the Solution does what the Problem states: four failures are each attributed to a rule or to none. The `-m 1`, `-s`, `-o -` and `-w` options are each needed and each explained. The untimed warm-up `transfer` is there only so the one-second limit does not catch curl-mcp's set-up. It is explained, so it stays.
3. Truth (item 4), no fix: "the first transfer `curl-mcp` makes pays a one-time set-up" has no case. It is an observation the program works around, not something the test proves. The author may reword it to "was slow enough to need a warm-up here" or add a case that times a first transfer.
4. Truth (item 5), no fix: "`f2` holds every request under `/reports`" restates the rule, but only `/reports/q3.txt` is requested, so the test proves one request. Reading it as a description of the rule, as `--fault` takes it, it stands.
5. Truth, no fix: the Windows-only behaviour ("the 200 OK it wrote to a client that had already given up") is correctly bounded in the claim and the Discussion, and the regex accepts "nothing" elsewhere. verified.yml covers windows only, so the Linux and macOS arms of that alternation are unproven until those platforms run.
6. Item 7: no refusals occur here. The 503, 500 and drop are faults the test sets, not server defaults, so nothing to add.
7. Reader and voice (items 8, 10): readable alone; "AI", "HTTP", "MCP" and "SDK" are spelled out on first use. No exclamation marks, "simply" or "just". The See Also links are pointers only.
8. Machine (items 11, 12): the Problem sentence is enough to select the recipe from the index. Case ids and the regexes pin exact output lines, so a port could implement from them.

No cases were changed or added.
