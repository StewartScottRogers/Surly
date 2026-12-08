# Name the Task-returning local functions of part 6, moving a client to another protocol, with the Async suffix (18 recipes)
key: reflow-async-names-06-07-moving-a-client-to-another-protocol
kind: reflow
recipes: [ftp-move-a-client-to-sftp-from-an-agent, ftp-move-a-client-to-sftp-in-csharp, ftp-plan-a-move-from-recorded-traffic, ftp-port-an-ftp-job-to-curl-api, http-check-a-ported-client-matches, http-move-a-client-to-https-from-an-agent, http-move-a-client-to-https-in-csharp, http-move-logins-from-basic-to-digest-from-an-agent, http-move-logins-from-basic-to-digest-in-csharp, http-move-uploads-to-s3-from-an-agent, http-move-uploads-to-s3-in-csharp, http-run-old-and-new-clients-side-by-side, mqtt-move-a-device-to-mqtt5-from-an-agent, mqtt-move-a-device-to-mqtt5-in-csharp, pop3-move-a-mail-client-to-imap-from-an-agent, pop3-move-a-mail-client-to-imap-in-csharp, tftp-move-a-firmware-fetch-to-http-from-an-agent, tftp-move-a-firmware-fetch-to-http-in-csharp]
depends: []
status: ready
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/07-moving-a-client-to-another-protocol`.
## Acceptance
- [ ] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [ ] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [ ] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [ ] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
