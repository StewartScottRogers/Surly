<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: surl-recover-a-pipeline-from-a-midway-fault

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), reading recipe.yml, recipe.adoc and verified.yml (status verified, surl 0.1.16, curl 8.23.0, 2026-12-06, Windows only; all 13 cases pass). I did not re-run verify.py. The See Also targets all exist.

1. Fixed (minor, item 9): the Discussion used `STOR` without saying what it is. It now reads "`STOR` (the FTP command that stores a file)". No case or claim changed.
2. Open (item 7, for the author): the Discussion explains that `surl` refuses uploads unless `--allow-uploads` is given, and why, but this recipe has no case for the refusal. The reason is cited to `surl-readme`, and other recipes prove it (`ftp-list-and-upload`, 550 and curl exit 25). Item 4 says a claim with no case is a guess. Either add a case here (run the FTP upload against a second surl without `--allow-uploads`, expect 550 and exit 25) or reduce the sentence to a pointer to that recipe. I did not add the case, because it needs a second server and a fresh verify.
3. Open (items 4 and 5, minor): three statements rest on citation only, with no case here. They are that `close=reset` can lose unread data, that `curl` retries only transient errors and does not count a broken answer as one, and that `--ssl-reqd` upgrades the FTP control connection before the password goes. The second is backed in part by `retry-alone-is-not-enough`. The first and third are cited and plausible. None blocks acceptance, but the wording "may be lost" is properly hedged and should stay hedged.
4. Observation (items 1 and 3): the solution fits the Problem. The retry options sit on the S3 transfer only, and the log cases show the first two steps ran once. Every option listed in recipe.yml is explained with what it does here. No option exists only to make a test pass.
5. Observation (item 12): case ids and claims are specific enough for a port to implement from. One caveat: `three-cuts` and `first-two-once` depend on exact `surl.log` wording, which is surl's own contract and is stated in the claims.
6. Observation: verified on Windows only. Publication across all three platforms is the verifier's business, not a fault in the recipe.
7. Voice (item 10): plain and dry. There are no exclamation marks and no "simply" or "just".
