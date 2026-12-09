<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: scp-copy-a-file-both-ways

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), Book/AI.md, recipe.yml, recipe.adoc and verified.yml (verified 2026-12-09 on Windows, surl 0.1.18, curl 8.23.0, all six cases pass). I did not re-run verify.py.

1. Fixed (minor, item 9): "URL" was used unexpanded in the Discussion. Now spelled out on first use.
2. Fixed (minor, item 9): "SFTP" was unexpanded in See Also. Now spelled out.
3. Open, minor (items 4 and 12): the `uploads-off` claim says "the folder is unchanged", but the case asserts only exit 25. Nothing checks that `other/deploy.txt` is absent. The Discussion does not repeat the claim, so the prose is safe. For the author: add a file-absent assertion to the case if the schema allows, or drop the clause from the claim. I did not change the case.
4. Open, minor (item 4): "anyone who can log in could otherwise write into everything `surl` serves" is a rationale, not a tested claim. It reads as the reason for the default, which item 7 asks for, so it is acceptable. Keep it as stated reasoning, not as a behaviour.
5. Open, minor (item 1): the Solution block shows only the upload. The download appears in one prose line, so a reader who wants both directions copies it from the claims block. Acceptable; the Problem's "give it back" is covered by `download` and `round-trip`.
6. Note: `round-trip` depends on `solution` having run first. The runner order covers that, but a port implementing the cases independently must keep the order.

Fitness, truth, reader and voice checks found nothing else: no exclamation marks, no "simply" or "just", no "always/never/every", every option used (`--directory`, `--throwaway-hostkey`, `--user`, `--allow-uploads`, `-k`, `-u`, `-T`, `-o`, `-s`, `-S`) is explained in context, and both refusals (exit 25, exit 67) have cases.
