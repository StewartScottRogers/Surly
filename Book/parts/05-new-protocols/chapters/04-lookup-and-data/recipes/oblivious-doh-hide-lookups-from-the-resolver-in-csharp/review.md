<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oblivious-doh-hide-lookups-from-the-resolver-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, recipe.yml (12 cases), recipe.adoc, program.cs exit paths and verified.yml (all 12 cases pass, Windows only, 2026-12-11; I did not re-run verify).

1. Fitness (1 to 3): the Solution does what the Problem says, including naming proxy or target on failure. Nothing is there only to pass the test. No finding.
2. Truth (4 to 6): every Discussion claim maps to a case (log, two-names, not-in-zone, proxy-down, target-down, https-*, the three refusals). Every option used is explained. No finding.
3. Fixed, item 9: the Problem used "DNS", "HTTPS" and "DoH" unspelled. Now spelled out in the Problem; "Oblivious DoH" is glossed on first use in the Discussion; the duplicate spelling in the Solution was shortened.
4. Fixed, item 14: three Discussion paragraphs ran past 60 words (the log paragraph, the HTTPS certificate paragraph, the two-options paragraph). Each is split into two.
5. Fixed, item 4: "It prints the exit code" was wrong (the program returns it as the exit code), and "what a test harness would assert on" was a guess. Now: "It exits 0 ... and 1 ...". Also removed "the last" from "the last lines of odoh.log", which the log case does not show.
6. Fixed, item 13: added a pointer to the encrypted-dns C# recipe for a reader who needs one encrypted resolver and not the split. It was only in See Also.
7. Left, item 7: the refusals (one option without the other, and DohUrl beside the pair) say they match the command line but not why refusing is the default. The recipe has no case for the reason, so I did not add a claim. The author may ask the Curl side for the reason.
8. Left, item 8: the console recipe is cited for the stand-in's details; the C# recipe can still be read alone, so no finding.

No case was added or changed.
