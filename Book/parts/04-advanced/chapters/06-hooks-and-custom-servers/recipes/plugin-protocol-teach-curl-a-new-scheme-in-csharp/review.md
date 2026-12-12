<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: plugin-protocol-teach-curl-a-new-scheme-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs and verified.yml (verified 2026-12-11 on Windows only, all four cases pass; not re-run). Bibliography keys and See Also anchors exist.

1. Fitness (1, 3): the Solution answers the Problem; the PATH-before-Create ordering is the simplest route, since the feature has no curl option. No change.
2. Acronyms (9), fixed: URL (Problem) and HTTP (helper paragraph) were not spelled out; both now are.
3. Paragraph length (14), fixed: split the first paragraph (client lookup / PATH change), the Windows shim sentence, the put paragraph (upload / test read-back) and the closing paragraph (scope / when not to use).
4. Unproven claim (4, 5), fixed: "At start-up the engine lists..." and "every request through this client is made with the PATH it was created with" had no case. Reworded to what the cited ADR and the cases show: the client looks for helpers when created; `ledger://` is a scheme no helper serves.
5. Unproven claim (4, 5), fixed: "a Windows machine without sh needs an .exe helper" was a guess. Reworded to say a machine without `sh` needs a helper of another kind, which this recipe does not test.
6. Open, for the author: "the number curl would have exited with" for code 56 is true only if the cited Curl ADR says so; no case asserts it. Either cite it or add a case for the exit-code mapping.
7. Open, for the author: `exit-codes: [0, 1]` in recipe.yml omits 56, which a case asserts through `CurlException.Code`. Not changed, as recipe.yml cases and metadata are the author's.
8. Open (7): the unknown-scheme refusal does not say why it is the default or which option loosens it. The only loosening is installing a `curl-proto-<scheme>` helper, which the recipe shows; one sentence saying so would satisfy it.
9. Open (13): the Problem is phrased around the reader's test; a search for "custom URL scheme curl C#" would still find it by title. Acceptable.
10. Verification covers Windows only; Linux and macOS (where the executable bit path in `MakeHelperRunnable` matters) are not yet recorded.
