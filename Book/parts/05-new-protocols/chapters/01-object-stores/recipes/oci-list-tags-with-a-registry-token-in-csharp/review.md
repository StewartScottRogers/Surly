<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oci-list-tags-with-a-registry-token-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md, with the pinned builds of .rel/p23 (surl 0.1.16, Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, dotnet 11.0.100) on 2026-12-05, windows: the 6 existing cases passed before the fixes, and all 7 cases pass after them; lint reports 0 findings.

## Findings
1. Fixed (rubric 7): the Discussion did not say why a request without a token is refused, or which option loosens that. Added a paragraph naming `AllowAnonymous`.
2. Added a missing case, `anonymous-needs-no-token`, to prove finding 1: a registry with `AllowAnonymous` and no account answers the tag list 200 with no token and no password. `list-tags.cs` gained an `anonymous` mode, its header comment says so, and the account is now added only in the other modes. The six earlier cases are unchanged.
3. Fixed: the Discussion did not say what the program's exit codes mean. Added a paragraph that restates the cases.
4. Fixed (rubric 5): "in lexical order whatever the order of `index.json`" claimed more than one seeded order shows. It now reads "although `index.json` lists `latest` first".
5. Fixed (rubric 5): "The token endpoint is the one place that takes it" was a universal claim with no case. It now reads "The place for it is the token endpoint".
6. Fixed (rubric 9): URL is now spelled out on its first use as a word in the prose.
