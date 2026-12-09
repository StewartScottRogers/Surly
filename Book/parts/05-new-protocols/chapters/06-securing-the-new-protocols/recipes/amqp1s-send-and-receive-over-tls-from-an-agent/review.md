<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: amqp1s-send-and-receive-over-tls-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12) and Book/AI.md, reading recipe.yml, recipe.adoc, program.cs and verified.yml (status verified, all eight cases pass, 2026-12-09, windows only). I did not re-run verify.py; the verified.yml is dated today.

1. Fitness (1 to 3): the Solution does what the Problem states, with `-u`, `--cacert`, `-d` and `-m` each needed. No option exists only to pass the test. No finding.
2. Fixed (item 9): "JSON" was not spelled out. It now reads "JavaScript Object Notation (JSON)".
3. Fixed (item 6): `wait_for_event` used `kinds`, `store` and `name` in program.cs with no word in the Discussion. They are now described, as what they do here.
4. Fixed (items 4, 5): "the password crosses the network in clear" had no case. Reworded to "over plain `amqp1://` the PLAIN password is not encrypted", a restatement of the RFC 4616 citation and the `plain-refused` case.
5. Fixed (item 5): "Every non-zero exit of `curl` makes the call a tool error" overreached. It now names the three exits the cases show (67, 60, 28). Also noted that the `nothing-waiting` case uses `-m 2`, not the `-m 10` described for the other calls.
6. Truth (items 4, 7): each refusal (plain-refused, wrong-password, no-login, untrusted-certificate, nothing-waiting, needs-a-certificate) has a case, and the default and the loosening option (`--allow-plaintext-auth`) are stated. No finding.
7. Reader and Machine (8, 10 to 12): readable alone, voice plain, no exclamation marks, "simply" or "just". Case ids and claims name exit codes and messages specifically enough to port. Not a fix, a note for the author: verified.yml covers Windows only; the other two platforms are not yet shown.

No case was changed or added.
