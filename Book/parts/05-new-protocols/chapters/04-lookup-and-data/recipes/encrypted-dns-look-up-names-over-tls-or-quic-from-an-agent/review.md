<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: encrypted-dns-look-up-names-over-tls-or-quic-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` (items 1 to 14), with `recipe.yml`, `recipe.adoc`, `look-up-over-encrypted-dns.cs` and `verified.yml` (all nine cases pass on Windows, surl-mcp 0.1.18, curl-mcp 0.4.0, 2026-12-11), `lint.py` after the fixes, the bibliography, and Curl's ADR-1070 for the `--dns-over-quic` trust claim. No case was changed and none was added.

1. Fixed (item 14). Five Discussion paragraphs ran 75 to 82 words with two or three ideas each. I split each where its idea changes: the `start_server` sentence from the transport and certificate sentences, the port-0 result from the fixed-port refusal, the `curl` tool's reply from `--dns-over-tls`, `--dns-over-tls` from `-s`, `-S` and `--max-time`, trust with `--cacert` from the failure without it, and the one-resolver refusal from the `--dns-over-quic` trust paragraph. No wording changed in these splits. Every paragraph is now 62 words or fewer.
2. Fixed (item 6). The DoQ listener paragraph listed `--dns-transport quic`, `--cacert` and `--dns-json` without saying what each does in this call. It now says: `--dns-transport quic` sends the query over DoQ, `--cacert` trusts the test certificate, and `--dns-json` prints the answer as one line of JSON. That restates the `quic-listener-answers` case.
3. Checked, no change (items 4, 5, 7). Every Discussion claim maps to a case or a citation. The claim that `--dns-over-quic` uses only the system trust store is cited to `curl-adr-1070`, and that ADR says so (line 29, and line 39: `-k`, `--cacert`, `--capath` do not reach the resolver). The `quic-ignores-cacert` case shows the result. The untrusted-certificate refusal says why (a self-made certificate) and names the loosening option (`--cacert`).
4. Checked, no change (items 1, 2, 11, 13). The Problem asks for DoT or DoQ; the Solution uses DoT. The Discussion says, with a case, why DoQ cannot be used against a test server and when to use it instead. It also names the neighbouring recipe for reading the DNS answers themselves. "Every host name" is per call: an agent must put `--dns-over-tls` on each `curl` call. The Discussion says "for the whole call", which is accurate.
5. Note for the author, no change (item 8). See Also links `encrypted-dns-look-up-names-over-tls-or-quic-in-csharp`, which is not written yet (task 0456, parked). Lint reports it, and the site shows its planned title marked "to come". The link is a pointer, not a prerequisite, so the recipe still reads alone.

## Review of 2027-01-01

Verdict: accept with fixes

Reviewed on 2027-01-01 by a reviewer who did not write the recipe, against `Book/REVIEW.md` items 1 to 14 and the changes since 2026-12-27. `lint.py` and `verify.py --no-write` were run on Windows with the pins of Surl 1.0.0 and Curl 1.0.2, after the fixes: verified. The sections above describe earlier text.

1. Item 4: removed the untestable sentence about hosts before v0.4.0-preview.33.
2. Item 14: split two long paragraphs.
