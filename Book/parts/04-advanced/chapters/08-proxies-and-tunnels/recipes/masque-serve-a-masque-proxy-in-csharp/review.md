<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: masque-serve-a-masque-proxy-in-csharp

Verdict: accept with fixes

Reviewed 2027-01-01 by a reviewer who did not write the recipe, with Curl v1.0.2 and Surl v1.0.0 on Windows; lint and verify run after the changes. Linux and macOS not run.

1. Added case `tcp-is-not-carried` (program scenario `tcp`).
2. Item 14: split the limit paragraph.

## Earlier review

Verdict: accept, with the findings below fixed by the reviewer

An independent review, by an agent that did not write the recipe, 2026-12-24. Checked with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows. Linux and macOS were not run.

Found and fixed:

1. `VerifyPeer = false` was explained only as accepting two certificates. It now says that it also leaves the server behind the proxy unchecked, and belongs in tests.
2. "Can only have come through the proxy" gave no reason. It now says that TCP goes straight to the server.
3. The cases had the default limit of 60 s, short for a first `dotnet` build on a busy machine. Fixed: `timeout: 120`.

Minor, left as it is:

- Surl's `masque` help says a wrong login is `403`; the upgrade request is answered `407`, as the cases show. Nothing here tests a wrong login in a CONNECT over HTTP/3.
- `outside-loopback` needs a route to 192.0.2.1, so it would fail on a machine with no network.
