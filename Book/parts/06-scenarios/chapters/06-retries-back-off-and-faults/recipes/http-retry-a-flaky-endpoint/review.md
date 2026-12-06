<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-retry-a-flaky-endpoint

Verdict: accept with fixes

Checked against Book/REVIEW.md (all twelve points), with recipe.yml, recipe.adoc and verified.yml read in full, `verify.py http-retry-a-flaky-endpoint` re-run on the pinned programs (.rel/p26: verified, all ten cases pass, Windows only) and `lint.py` re-run (0 findings) after my edits.

1. Fitness (1 to 3): the Problem is the reader's (a client that must back off on 503, a server that fails twice then serves) and the Solution does exactly that with the smallest option set: one `--fault` rule, `--retry 3`. Every listed option is used and explained; none is there only for the test. No change.
2. Fixed, minor (point 10, "every"/"just"): "looks broken to every other client" is an unproved universal; now "to any client that did not ask for it". "not just the final status" used the banned word; now "not the final status alone".
3. Fixed, minor (points 4 and 5): "the wait starts at one second and doubles each time" claimed more than the cases show (only the 1 s and 2 s waits are asserted, never a 4 s wait). The sentence now says the test saw the first two waits, one second and two.
4. Fixed, minor (point 6): `--retry-delay 1` "before every retry" now reads "before each of the two retries here", which is what the fixed-delay case proves.
5. Not fixed, for the author (points 4 and 7): the Discussion says `reply` "must be an HTTP error status, 400 to 599" and lists the statuses curl treats as transient (408, 429, 500, 502, 503, 504). No case refuses a reply outside 400 to 599, and only 503 and 404 are exercised for the transient list. The second claim cites the curl manual, which satisfies the rubric. The first does not cite the Surl documentation. What would satisfy it: add a case that starts surl with `reply=200` (or similar) and asserts the refusal and exit code, or cite `surl-readme` at that sentence and say the test does not exercise it. I did not add the case because the refusal's exact message and exit code were not in the spec.
6. Not fixed, nit (point 9): "ID" in "the first rule's ID" is not spelled out. Use "identifier" or spell it out.
7. Point 8: the recipe reads alone; the See Also entries are pointers only, and all four linked recipes exist.
8. Points 11 and 12: the Problem sentence is enough to select this recipe from the index. The case ids and claims state the exact expected stdout, stderr lines and retry counts, so a port could implement from them. The `server-answered-two` and `warns-on-start` claims depend on the quoted surl log text, which a port must reproduce exactly.
9. Voice: plain and dry, no exclamation marks, no "simply".
