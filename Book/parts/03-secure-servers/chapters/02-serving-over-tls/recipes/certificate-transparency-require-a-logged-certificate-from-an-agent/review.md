<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: certificate-transparency-require-a-logged-certificate-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 14), reading recipe.yml, recipe.adoc, program.cs, ct-log.py and verified.yml (status verified, all seven cases pass, Windows only, surl-mcp 0.1.18, curl-mcp 0.4.0.0, ModelContextProtocol.Core 2.4.0). I did not re-run verify.py: the cases did not change, and my fixes are to prose only. `lint.py` reports nothing for this recipe after the fixes.

1. Fixed (item 6, item 4): the Discussion said `--ssl-no-revoke` "is in every call", but program.cs leaves it out of the `insecure` call (`-sS -k --require-sct log-list.json`). It now says the option is in every call that checks the chain, and that the call with `-k` checks no chain and leaves it out.
2. Fixed (item 14): the last Discussion paragraph held two ideas: that `curl` reads only embedded SCTs, and when not to use the recipe. It is now two paragraphs.
3. Fixed (item 2, item 11): the Problem named the Signed Certificate Timestamp but not Certificate Transparency, the term a reader searches for. It now says what an SCT is: "the signed promise of a Certificate Transparency log to publish them". The Discussion still spells out CT on its first abbreviated use.
4. Not changed (item 5): "its time is not in the future" has no case; it rests on the citation of <<curl-adr-1129>>, which the rubric allows. A case with an SCT dated in the future would need a change to `ct-log.py`, a fixture other cases share, so I did not add one. The author may want one in a revision.
5. Not changed (item 4): "`--ssl-no-revoke` ... for Windows" is a platform note with no case of its own, and the recipe is verified on Windows only. It reads as an explanation of an option, not a claim, so it can stay, but verification on Linux and macOS should confirm it does no harm there.

Items 1, 3, 7, 8, 9, 10, 12 and 13 pass as written. Every case has a specific id and claim; every refusal says why it is the default (fails closed, the list is the whole of the trust) and what changes it (`-k` does not; dropping `--require-sct` does); the when-not-to-use paragraph names <<https-serve-a-certificate-chain-from-an-agent>>, which exists. No exclamation marks, no "simply", no "just".
