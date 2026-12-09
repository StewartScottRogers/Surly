<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: file-read-a-local-file-with-curl

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 12, recipe.yml, recipe.adoc and verified.yml; `verify.py` re-run (all five cases pass on windows, curl 8.23.0); `lint.py` clean for this recipe; the See Also key `tftp-download-a-file` exists.

1. Truth (4, 5): the Discussion made claims with no case: "nothing else [than empty or `localhost`] is accepted", the Windows `file:///C:/...` form, writing a space as `%20`, and "not yours to open" (a permissions refusal). Fixed by removing the Windows, `%20` and permissions claims, and by cutting "nothing else is accepted" down to what `localhost-host` proves. No case was changed.
2. Truth (5): in the same paragraph, the sentence "A file that cannot be read ... " now reads "A file that is not there makes `curl` exit `37`", which is the `missing-file` case.
3. Not fixed, optional (4, 12): a refused foreign host is a worthwhile case. I tried `curl -s "file://example.com/..."` by hand and it exits 3, but I did not add it, so the Discussion does not claim it. A case `foreign-host-refused` (exit 3) would let the Discussion say so.
4. Not fixed, optional (12): `exit-codes` in recipe.yml lists 0 and 37, yet `relative-refused` expects 3. Add 3 to the list if lint's convention is that it covers every case.
5. Not fixed, minor (7): the Discussion says why a relative path is refused (`data` read as a host), which is correct, but the refusal is a restatement of curl's rule, not shown by a case. Acceptable.
6. Reader (8, 9, 10): reads alone; no acronyms left unspelled (`URL` appears only in the case claim, which the reader sees in the generated block); voice is plain, with no exclamation marks, "simply" or "just". Fitness (1 to 3): the Solution solves the stated Problem with the simplest option (one `curl` command).

Fixes listed: removal of the unproven sentences in Discussion paragraphs 2 and 3 of recipe.adoc. `verified.yml` is untouched; prose-only edits do not change the cases.
