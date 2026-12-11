<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dane-check-a-certificate-against-tlsa-records-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md items 1 to 14, reading recipe.yml, recipe.adoc, program.cs and verified.yml (status verified, all seven cases pass, Windows only, curl-mcp 0.4.0.0, surl-mcp 0.1.18, ModelContextProtocol.Core 2.4.0, 2026-12-11); verify.py was not re-run, and lint.py reports nothing for this recipe after the fixes below.

1. Item 14, fixed. Six Discussion paragraphs ran past one idea or about 60 words. Split them with no word changed: the DANE paragraph before "The record counts only"; the `start_server` paragraph before "The second listens"; the `add_dns_zone` paragraph in three, before "The bytes are usage" and before "The owner `*._tcp.www`"; the `curl` tool paragraph before "`--cacert server.pem`"; the refusing-side paragraph before "The `curl` tool's answer".

2. Item 1, no change needed. The Problem asks to refuse a certificate the records do not vouch for. The Solution shows a refusal because no answer validates from the root, not because a signed record fails to match. The Discussion says this plainly, says the signed cases are not run, and cites the decision record for what they would do. That is honest about the limit set by the real root. The Discussion does not overclaim it.

3. Item 4, minor, not changed. "`curl-mcp`'s `transfer` tool has no field for `--dane`" has no case and cites `mcp-spec`, which says nothing about curl-mcp's tools. Other agent recipes in the book use the same wording and citation, so this is a book-wide pattern, not something to fix in this recipe alone. A citation to the curl-mcp tool list, or a case that lists the `transfer` tool's fields, would satisfy it everywhere.

4. Items 5 and 7, no change needed. The claims that are not cases ("checks every signature itself, from the root's keys", "through a real resolver that proves the zone unsigned, the certificate stands on `--cacert` alone", the signed-match and signed-mismatch outcomes) all cite curl-adr-1156. Each refusal says why: no answer that validates, a resolver that is not there (fails closed), and `-k` not turning DANE off. `--cacert` is named as the check that stands without `--dane`.

5. Items 9, 10, 11, 12, 13, no change needed. HTTPS, DNS, DANE, DNSSEC, UDP, TCP and SHA-256 are spelled out on first use. TLSA is the record type's name and has no expansion. There are no exclamation marks, and neither "simply" nor "just" appears. The Problem names DANE, TLSA, an agent and `curl --dane`. The case ids and claims carry ports, record bytes and exit codes a port could implement from. When-not-to-use is covered: an unsigned zone (sign it first) and a server reached by address (nothing is looked up), and See Also points to the console twin.
