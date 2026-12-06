<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-retry-a-flaky-endpoint-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, flaky.cs and verified.yml (status verified on 2026-12-05 with surl-mcp 0.1.16, curl-mcp 0.4.0.0, ModelContextProtocol.Core 2.4.0; windows only, 3 of 3 cases pass). I did not re-run verify.py.
## Findings
1. Fitness: the Problem is the reader's and the Solution is the simplest the two programs offer; each option in `flaky.cs` (`--retry 3`, `-f --retry 1`, `-w`, `--no-progress-meter`) is used by a case. No change.
2. Fixed (minor): "URL" and "ID" were not spelled out in this recipe. Now "Uniform Resource Locator (URL)" and "identifier (ID)" on first use in the Discussion.
3. Fixed (minor): "`reply=503` must be an HTTP error status" is a refusal claim with no case. Reworded to what the rule does here; no refusal is claimed.
4. Fixed (minor): removed "The rule was added after the server started, so nothing else had a chance to spend it", a claim with no case.
5. Note, not changed: the claim that `--no-progress-meter` keeps standard error free of the progress bar has no case of its own; the exact `standardOutput` in the solution case shows no bar, which supports it.
6. Note, not changed: verified on windows only; linux and macos await the next CI verify.
7. Cases are specific (exact output, exit codes, remaining counts) enough for a port to implement without the prose. Cases unchanged; none added.
