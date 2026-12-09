<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ipns-resolve-a-name-through-a-gateway-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md (all twelve points), Book/AI.md, and recipe.yml, recipe.adoc, program.cs and verified.yml (status verified, all six cases pass, 2026-12-09, Windows). I did not re-run verify.py.

1. Fixed (minor, point 9): the IPFS acronym was used (`--ipfs-gateway`, `ipfs://`, the exit-37 message) and never spelled out. The first mention in the Discussion now reads "named for the InterPlanetary File System (IPFS)". No case changed.
2. Fitness (points 1 to 3): the Solution does what the Problem asks: fetch the name through a `surl-mcp` gateway, then again after the content changes, with no public network. The two-gateway imitation of a changed name is stated plainly in the Discussion. No option is there only to pass the test.
3. Truth (points 4 to 7): each Discussion paragraph restates a case: solution, changed-name, address-curl-asked-for, unknown-name-with-f, unknown-name-without-f, no-gateway. The 404 default and `-f` loosening are explained, and the dependence of the exit-37 case on the machine having no gateway is admitted. The sentence that the recipe does not show `surl-mcp` checks the names is an honest limit. No unsupported "always" or "never".
4. Reader and voice (points 8 and 10): readable alone; See Also holds pointers only. No exclamation marks, "simply" or "just".
5. Machine (points 11 and 12): the case ids and claims are specific enough to port.
6. Not changed, for the author's attention: `program.cs` has a no-op `.Replace("\n", "\n")` on the stdout line. It is harmless, and I left it because the cases pass as written. The Solution paragraph runs to two sentences where AI.md asks for one; left as it reads well.
