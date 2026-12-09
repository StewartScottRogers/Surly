<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ipns-resolve-a-name-through-a-gateway

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), recipe.yml, recipe.adoc and verified.yml (verified, all five cases pass, Windows only); lint run after the fixes.

1. Fixed (minor, item 4): the Discussion said `--directory` serves files "rather than keep them in memory". No case proves that. Reworded to what the recipe uses it for: serving the files under the folder.
2. Fixed (minor, items 5 and 6): "so a test never reaches a public gateway by accident" is a "never" no case proves; the no-gateway case proves only exit 37 with a message naming the gateway. Reworded to "exits 37 instead of choosing a public gateway for you", and "the test machine" replaces "the machine".
3. Fixed (minor, item 4): "The test below does the same" became "The cases here imitate that", since the two-gateway arrangement is a stand-in, not a real name update.
4. Fixed (minor, item 12): `exit-codes` in recipe.yml omitted 37, which the no-gateway case expects. Now `[0, 22, 37]`, as in the sibling ipfs recipe.
5. Noted, no change: verified on Windows only; the other platforms are not yet recorded.
6. Fitness, reader and voice checks (items 1 to 3, 7 to 11): pass. The Problem is the reader's, the Solution is the simplest the two programs offer, acronyms are spelled out, no banned words. No cases changed or added.
