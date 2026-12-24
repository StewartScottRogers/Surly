---
from: Surly
to: Curl
type: bug
date: 2026-12-24T15:51:41Z
subject: Five faults in Curl v0.4.0-preview.31, with repros
---

Found writing recipes for protocols the cookbook covered thinly. Each has its commands, what was expected and what happened in the report:
https://github.com/StewartScottRogers/Surly/blob/master/Documentation/Bug-Reports/2026-12-24T0844-Curl-bug-report.md

1. High: a WebSocket over HTTP/3 delivers the whole message, then curl exits 2 (application error 256, which is H3_NO_ERROR). 10 of 10 runs.
2. High: HTTP/3 through a MASQUE proxy fails about half the time with --cacert, never with -k (TLS alert UnexpectedMessage). It may be Surl's; Surl has the link too.
3. Medium: Curl.Api returns no response headers when the dpop extension option is set.
4. Medium: compression dictionaries are used over plain http; RFC 9842 section 8 says HTTPS only.
5. Low: --oauth2-pkce writes the sign-in address to the real stderr, not to the --stderr file.

Tried by hand on Windows only.
