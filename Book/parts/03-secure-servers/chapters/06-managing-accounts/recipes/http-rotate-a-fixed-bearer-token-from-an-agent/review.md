<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-rotate-a-fixed-bearer-token-from-an-agent
Verdict: accept with fixes
Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, rotate-token.cs and verified.yml, and re-run on 2026-12-04 with the pins in .rel/p23 (surl-mcp 0.1.16, curl-mcp 0.4.0-preview.8): lint.py 0 findings, verify.py 4 of 4 cases pass on windows, build.py --only clean.

## Findings
1. Fixed. The Discussion told the agent to read the `remove_account` warning "as a sign the server is open". The warning and the `solution` and `removal-warns` cases say the opposite: the server still asks for a login. The sentence, and its advice to fetch with the old token rather than none (both are answered 401), is replaced with the correct reading of the warning.
2. Fixed. The Discussion did not say why the refusal after the last removal is the default. It now says that taking a credential away never widens access.
3. Fixed. "Every client holding the old token fails from that moment" went past the test, which makes one new fetch with the old token. It now says such a client is refused on its next fetch.
4. Fixed. "Its own process and connection" had no case. It now says each fetch is a separate `curl` tool call.
5. Fixed. "Changes nothing" after the second `add_account` was wider than the `refusals` case, which checks only that `token-one` still works. The words are removed.
6. Fixed. The text credited `--cacert` with keeping the token inside TLS. `--cacert` trusts the self-signed certificate; the HTTPS URL puts the token inside TLS.
7. Fixed. API and URL are now spelled out on first use.

No case was added or changed.
