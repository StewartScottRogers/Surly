<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-resume-an-interrupted-upload
Verdict: accept with fixes
Checked against Book/REVIEW.md items 1 to 14, with surl 0.1.18 and curl 8.23.0 (pins .rel/p34): lint passes and `verify.py` reports all 13 cases passing on Windows (Linux and macOS not run by this lane).

## Findings

1. Fitness (items 1 to 3): met. `-C -` with `-T` is the simplest resume the two programs offer, and the Solution output (134,464 bytes sent, file identical) is exactly the Problem's "send only the rest". No option exists only to pass the test.
2. Truth (items 4 and 5), fixed: the Windows paragraph said a run "showed it as a blank line after each line in some runs" and "nothing about the commands differs". Neither has a case. I cut both and kept only what the cases show: they strip carriage returns with `tr -d '\r'`, because the trace on Windows can end its lines with one.
3. Truth, fixed: the Discussion said `surl` "prints no warning" for `--allow-uploads`. No case shows that; I removed the clause.
4. Truth, not fixed (cases may not change): the claim of `uploads-off` says the server answers `APPE` with `550 Not permitted`, but the case checks only exit 25 and the claim never sees the reply text. Suggest adding a `-v` run with `stdout-matches` on `550`. The `without-C-starts-over` claim says `STOR`, but its case checks only the 200,000 bytes sent, not the command. Same suggestion.
5. Refusal (item 7), partly met: the Discussion says why `APPE` is refused (no `--allow-uploads`) and which option loosens it. It does not say why uploads are off by default. I did not invent a reason; the author should add one from the Surl documentation.
6. When not to use (item 13), fixed: added that `-C -` is the wrong choice when the local file has changed since the first attempt, and to use no `-C` instead. This follows from the `never-compares` and `without-C-starts-over` cases. The recipe already links the download recipe and says to compare with `cmp`.
7. Reader (items 8 to 10): met. FTP is spelled out on first use; the commands `SIZE`, `APPE`, `REST` and `STOR` are named and described; no exclamation marks, "simply" or "just". The recipe reads alone, and the cross-references are pointers.
8. Length (item 14), fixed: the first three Discussion paragraphs were each over 60 words. I split them into one idea each, and split the `--allow-uploads` and `--allow-anonymous` text. The final paragraph, which lists the options, is still long, though each of its sentences is one option. The author may wish to split it.
9. Machine (items 11 and 12): met. The one-sentence Problem identifies the recipe, and the case ids and claims name the commands and byte counts, so a port could implement from them.

Minor fixes made, all in `recipe.adoc`: findings 2, 3, 6 and 8. No case was changed or added.
