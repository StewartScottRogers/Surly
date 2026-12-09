<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: abfss-use-a-data-lake-over-tls

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), reading recipe.yml, recipe.adoc and verified.yml (status verified, surl 0.1.18, curl 8.23.0, all 16 cases pass, Windows only). I did not re-run verify.py.

1. Fixed (item 9): "URL", "REST" and "API" were used without being spelled out. The Problem now spells out Uniform Resource Locators (URLs); the Discussion spells out Representational State Transfer (REST) application programming interface (API).
2. Fixed (item 7): the Discussion explained the refusals but not which option loosens each. Added one sentence: writing and listing are each off until asked for, `--allow-uploads` loosens the first and `--list-directories` the second. It restates the cases `uploads-off` and `listing-off`. The author may still want to say why they are off by default; no case supports a reason, so I wrote none.
3. For the author (item 4): "as an Entra ID access token is sent" is a statement about Azure, backed by no case. Cite a source in the bibliography or drop the clause.
4. For the author (items 4, 5): "`surl`'s `abfss` listener is TLS from the first byte" has no case. No case sends plain text to the listener and sees it fail. Add one, or soften to what `needs-a-certificate` proves (no certificate, exit 58).
5. For the author (item 5): "For every error status `curl` writes nothing to standard output ... exits 22" is proved for 401, 403 and 404 only. Say "for each of these statuses", or add a case.
6. For the author (item 3): the Solution shows the `main` server with `--list-directories` and a Shared Key `--user`, neither of which the Solution case uses; they serve other cases. The reader running only the Solution gets more than they need. Acceptable, but the prose could say these two options are for the later claims.
7. Item 4, minor: "refused by `curl` itself ... before any request" (exit 3) and the same for exit 4 rest on the exit code and message only; no case shows no request was sent. Tolerable.

Fitness, voice (no exclamation marks, "simply" or "just"), exit codes list and case ids are in order.
