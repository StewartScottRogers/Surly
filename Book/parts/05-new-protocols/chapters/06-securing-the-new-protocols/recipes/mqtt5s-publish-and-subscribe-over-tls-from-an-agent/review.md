<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: mqtt5s-publish-and-subscribe-over-tls-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12) and Book/AI.md, reading recipe.yml, recipe.adoc, program.cs and verified.yml (status verified, all six cases pass, Windows only, 2026-12-09); I did not re-run verify.py. The cross-reference targets and bibliography keys all exist.

1. Fixed (item 5): the Discussion said an untrusted certificate fails "with no MQTT packet sent". No case shows what was or was not sent. Removed the clause; the case proves exit 60.
2. Fixed (item 4): the Discussion explained exit 56 as plain MQTT sent "where surl expects a handshake". The case proves only the exit code and that curl read nothing. Reworded to the case's claim.
3. Fixed (items 4, 5): "A publish at quality of service 0 is not acknowledged" is a protocol fact with no case; added the citation `<<mqtt5>>`. The further claim that curl "can return before the broker has kept the message" is a reason for the wait, not something a case proves; I left it hedged ("can") and it is the author's to cover with a case if wanted.
4. Open (item 7): the Discussion says why each TLS failure happens but not why refusing a self-signed or wrongly named certificate is the default, nor which option loosens it (curl's `--insecure`, for instance). Adding that needs a new case (a subscribe with the loosening option succeeding), which also needs a scenario in program.cs. Left for the author; I did not add it.
5. Open, minor (item 6): `--allow-anonymous` is described as what it does in general; no case shows a refusal without it. Acceptable, but a claim of "needed here" would need a case.
6. Note: verified on Windows only. Status for Linux and macOS comes from the next three-platform verify.

Fitness, reader and machine items (1, 2, 8 to 12) pass: Problem and Solution match, acronyms are spelled out on first use, the voice is plain with no exclamation marks, "simply" or "just", and case ids and claims are specific enough to port.
