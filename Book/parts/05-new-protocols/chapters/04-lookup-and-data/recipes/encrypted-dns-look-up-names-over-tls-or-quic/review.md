<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: encrypted-dns-look-up-names-over-tls-or-quic

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 14), Book/AI.md, recipe.yml (12 cases), recipe.adoc, and verified.yml (status verified, all 12 cases pass, surl 0.1.18 and curl 8.23.0, Windows, 2026-12-11); lint.py passes. verify.py was not re-run: verified.yml is from today on the current pins.

1. Item 14 (fixed). Three Discussion paragraphs ran to 95-150 words with two or three ideas each: the transports paragraph, the DoT trust paragraph and the DoQ paragraph. Each was split at its idea boundary, with no wording change beyond a joining clause ("Against this server it does not work, though the DoQ listener answers"). Every paragraph is now about 60 words or less.
2. Item 5 (fixed). "Plain DNS is not served at all" said more than the case `no-plain-dns` proved, which tests plain DNS over TCP only. Reworded to "No plain DNS listener is started", which is what `--dns-transport tls,quic` sets up, followed by the tested TCP reset.
3. Item 7 (fixed). Exit `56` was given without its meaning; added "a failure receiving data", curl's meaning of that code.
4. Item 1 (no change). The Problem offers DoT or DoQ, but the Solution uses only DoT. The Discussion says why, with cases (`quic-ignores-cacert`, `quic-ignores-insecure`, `quic-listener-answers`) and a citation (curl-adr-1070, curl-adr-1353), and says when DoQ is the right choice. That is the correct answer for a reader with this problem against a test server; the DoQ-against-a-system-trusted-server path has no case and cannot have one without touching the system trust store, and the prose marks it as advice from the ADR, not as tested.
5. Items 8 and 13 (no change). The See Also links to the C# and agent siblings point at recipes not written yet; both are planned (editorial/plan.yml, Backlog task 0456) and the site shows them as to come. Item 13 is met: the last Discussion paragraph points to dns-resolve-names-over-tls for querying the server directly and to dns-look-up-a-name for plain DNS.

No case was changed or added. Items 2, 3, 6, 9, 10, 11 and 12 pass: every option used (`-s`, `-S`, `--max-time`, `--dns-over-tls`, `--dns-over-quic`, `--cacert`, `-k`, `--dns-transport`, `--directory`, `--cert`, `--key`) is explained for this recipe, every acronym is spelled out on first use, and the case ids and claims are specific enough to port from.

## Review of 2027-01-01

Verdict: accept with fixes

Reviewed on 2027-01-01 by a reviewer who did not write the recipe, against `Book/REVIEW.md` items 1 to 14 and the changes since 2026-12-27. `lint.py` and `verify.py --no-write` were run on Windows with the pins of Surl 1.0.0 and Curl 1.0.2, after the fixes: verified. The sections above describe earlier text.

1. Item 4: removed the sentence about `curl` before v0.4.0-preview.33; no case can test an old version, and the book follows the released one.
2. Item 5: "DoT is a TCP connection, which more networks let through" had no case or citation; now says only which transport each uses.
3. AI.md: added how to stop the server the Solution started (`kill %1`).
