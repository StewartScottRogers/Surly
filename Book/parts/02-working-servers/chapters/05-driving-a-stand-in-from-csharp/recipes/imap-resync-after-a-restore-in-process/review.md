<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-resync-after-a-restore-in-process
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, resync.cs and verified.yml, and re-run with the .rel/p23 pins (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, dotnet 11.0.100) on windows, 2026-12-03: after the fixes, lint has 0 findings, verify passes 7 of 7 cases, and the recipe's page renders with `build.py --only`.

## Findings
1. Fixed, case added: the Discussion said the client "always resyncs after" a restore, but no case restored the same snapshot twice, which is what a fixture does between many tests. Added case `again` and the program mode `again`: the values before and after two restores of one snapshot are 3 different values.
2. Fixed, case added: "a search for UIDs above the largest answers the largest" rested on the RFC 9051 citation only, and the naive case prints the same output whether or not `surl` does this. Added case `past-end` and the program mode `past-end`: `UID SEARCH UID 9:*` answers `* SEARCH 2`.
3. Fixed: `resync.cs` header comment lists the two new modes. The five earlier cases are unchanged.
4. Fixed: "which is all a client needs while UIDs keep their promise" claimed too much, since fetching only new UIDs misses deletions. It now says it finds the new mail and that this cache does not track deletions.
5. Fixed: the Discussion quoted `UID SEARCH UID 3:*` as the command, but the program searches from a varying UID. It now reads `UID SEARCH UID n:*`.
6. Fixed: UID is now spelled out at first use, in the Problem, and Uniform Resource Locator (URL) in the Discussion.
7. Fixed: reworded the paragraph on an unchanged restore ("The fixture does not have to change anything"), and added the second restore from finding 1.
