<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-run-many-transfers-with-a-multi-handle
Verdict: accept with fixes

Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, multi.cs and verified.yml; after the fixes below, lint.py reported 0 findings and verify.py passed on windows with the .rel/p23 pins (surl 0.1.16, dotnet 11.0.100, Surly.Libcurl 0.4.0-preview.8), 2026-12-05.

## Findings

1. Fixed (rubric 9): URL was not spelled out. The Problem now says "Uniform Resource Locators (URLs)" on first use.
2. Fixed (rubric 4, 5): "every time" had no case that requests a slow path again after the first hold. Removed.
3. Fixed (rubric 4): "`surl` warns on start" had no case. Removed; the sentence now says only that `--fault` makes the server misbehave on purpose. (A short manual run of surl 0.1.16 did print the warning.)
4. Fixed (rubric 5): "finish within moments of each other, in no fixed order" said more than the cases prove. It now says the three are held for the same time, so the claim allows any order.
5. Fixed (rubric 3): multi.cs built a `handles` list that nothing read. Removed the declaration and the `Add`; the generated blocks were rebuilt.
6. No change: the C listing stops at 15 URLs (`easy[16]`, `i < 16`) and has no usage check, while the port takes any number and exits 2 with no arguments. No case runs either limit and the Discussion claims neither.
7. No change: the C listing is not compiled by verify.
8. No change: verified on windows only.

No case was added or changed.
