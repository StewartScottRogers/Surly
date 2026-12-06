<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: s3-resume-a-ranged-download

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), reading recipe.yml, recipe.adoc and verified.yml (verified 2026-12-06, surl 0.1.16, curl 8.23.0, Windows; all five cases pass). I did not re-run verify.py.

1. Fitness (items 1, 3): the Solution solves the stated problem. The script, the one fault rule and `-r` are the least the two programs need; `--max-time` is a guard, not a test crutch. No change.
2. Problem wording (item 2), not fixed: "You want a connection dropped in the middle of a range, and the downloader to ask again" mixes the reader's problem with the test setup. A reader searching "resume interrupted S3 download" would still find it by title. Suggest: "Your downloader fetches big S3 objects a byte range at a time, and a dropped connection must cost only the bytes not yet received." Author's call.
3. Minor fix, listed (item 9): spelled out first use of POSIX (Portable Operating System Interface), HTTPS (Hypertext Transfer Protocol Secure) and AWS (Amazon Web Services) in recipe.adoc.
4. Minor fix, listed (items 4, 5): removed three Discussion claims with no case: that without `close=graceful` a reset discards unread bytes and the count depends on timing; that a test server should "never" be run with the rule outside a test; and that `surl` warns on start. Replaced with a plain restatement that the rule has no `times` or scope, so it cuts every connection that gets that far. If the author wants the reset claim back it needs a case (a reset run asserting a varying or lower count), or a citation to platforms.md.
5. Remaining unverified wording (item 4), not fixed: the TLS `close_notify` detail and "every bucket's host in us-east-1" (only `media.` is exercised; the certificate wildcard is untested for other buckets). Both are accurate restatements of the setup, so I left them; a second-bucket case would close it.
6. Voice (item 10): no exclamation marks, "simply" or "just". Good.
7. Machine (items 11, 12): the Problem is specific; case ids and claims are precise, and the solution regex pins the second try's start to the first's byte count. A port could implement from the cases. macOS is excluded in the cases with a stated reason.
8. Refusals (item 7): the 403 case explains why the script stops; the fault is explained as non-default. Satisfied.
9. Cases: no case changed, none added.
