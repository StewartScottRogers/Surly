<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: masque-serve-a-masque-proxy-from-an-agent

Verdict: accept with fixes

Reviewed 2027-01-01 by a reviewer who did not write the recipe, with Curl v1.0.2 and Surl v1.0.0 on Windows; lint and verify run after the changes. Linux and macOS not run.

1. False claim: "`--proxy-allow-origin` in `arguments` adds a range". `surl-mcp` refuses a range outside loopback unless it was itself started with `--allow-non-loopback`. The Discussion now says so, with case `a-range-needs-the-operator`. The allowed route is not tested here.
2. Added case `tcp-is-not-carried` for the TCP sentence.
3. The refused event's case now prints the target the Discussion says it holds; "datagrams and bytes each way" cut to what is tested.

## Earlier review

Verdict: accept, with the findings below fixed by the reviewer

An independent review, by an agent that did not write the recipe, 2026-12-24. Checked with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows. Linux and macOS were not run.

Found and fixed:

1. `-k` was explained only as accepting two certificates. It now says that it also leaves the server behind the proxy unchecked.
2. "It can only go through the proxy" gave no reason. It now says that TCP goes straight to the server.
3. The cases had the default limit of 60 s, short for a first `dotnet` build on a busy machine. Fixed: `timeout: 120`.

Minor, left as it is:

- Surl's `masque` help says a wrong login is `403`; the upgrade request is answered `407`, as the cases show. Nothing here tests a wrong login in a CONNECT over HTTP/3.
