<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-answer-one-path-with-an-error
Verdict: accept with fixes
Checked on 2026-12-04 against recipe.yml, recipe.adoc, one-path.cs, verified.yml and `verify.py` on windows with the .rel/p23 pins (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, dotnet 11.0.100): 5 of 5 cases pass.

## Findings
1. Fixed: URL was not spelled out on first use in the Discussion (rubric 9). It now reads "Uniform Resource Locator (URL)".
2. Fixed: the Discussion said the answer "can be any status in HTTP's error shape" without saying what that shape is, and only 503 and 404 have cases (rubric 5). It now reads "so it is not tied to 503", followed by the 404 example.
3. Not changed, for the author: the claim of case `any-status` still says "any status in HTTP's error shape" (rubric 12). A probe with a temporary copy of the program, outside the recipe, found 404, 418 and 599 applied, and 200, 302 and `abc` each served 200 with a `HookFailedEvent` (`Threw`, reply does not fit the http error shape). A later revision could name the accepted range in that claim, with cases at its edges. No case was added here, because the program has no argument for it.
4. Not changed: case `unread-answer` claims `Threw` for each request, but the program prints the failure and message of the first event only, with a count of 2. The same probe printed both events, and both were `Threw` with that reason, so the claim holds.

No cases were added or changed.
