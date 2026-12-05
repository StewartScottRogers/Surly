<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-take-timings-with-curl-easy-getinfo

Verdict: accept with fixes

Checked against surl 0.1.16, Surly.Libcurl 0.4.0-preview.8 and dotnet 11.0.100 on windows (`.rel/p23`), 2026-12-05, after the fixes below: `lint.py` reports 0 findings and `verify.py` passes 4 of 4 cases. `surl` with this recipe's `--fault` rule was also started by hand. The C listing was read, not compiled. `build.py` was not run, so the next build has to bring the changed `timings.cs` into `.generated/solution.adoc`.

## Findings

1. Fixed (`timings.cs`): the `double` timer was formatted with `:F6`, which follows the machine's culture. On a locale with a decimal comma the port would print `(1,500000)` where the C prints `(1.500000)`, and the `solution` case would fail. It now uses `CultureInfo.InvariantCulture`, with `using System.Globalization;` added. The Discussion says why.
2. Fixed (`recipe.adoc`): the port prints a usage line and returns 2 when given no URL, and the C listing did not, although the Discussion called the two line for line. The same check is now in the C listing. No case runs it, and `exit-codes` in `recipe.yml` does not list 2.
3. Fixed (`recipe.adoc`): URL was not spelled out. It is now, at its first use in the Discussion's prose.
4. Fixed (`recipe.adoc`): split the run-on sentence about `CurlGlobal.Init` and disposal.
5. Fixed (`recipe.adoc`): "the program stops before printing a line" held only when the first URL is the one that fails. It now says the program stops without printing timings for that URL.
6. Left: "`surl` warns on start" has no case. By hand, surl 0.1.16 printed `surl: warning: --fault: 1 fault rule(s) make this server misbehave on purpose`.
7. Left: the time ranges have wide margins, but a heavily loaded runner could still exceed 1 s for a cold pretransfer or first byte.

No case was added or changed.
