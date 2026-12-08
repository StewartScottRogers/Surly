# Name the Task-returning local functions of part 6, moving a client to another protocol, with the Async suffix (18 recipes)
key: reflow-async-names-06-07-moving-a-client-to-another-protocol
kind: reflow
recipes: [ftp-move-a-client-to-sftp-from-an-agent, ftp-move-a-client-to-sftp-in-csharp, ftp-plan-a-move-from-recorded-traffic, ftp-port-an-ftp-job-to-curl-api, http-check-a-ported-client-matches, http-move-a-client-to-https-from-an-agent, http-move-a-client-to-https-in-csharp, http-move-logins-from-basic-to-digest-from-an-agent, http-move-logins-from-basic-to-digest-in-csharp, http-move-uploads-to-s3-from-an-agent, http-move-uploads-to-s3-in-csharp, http-run-old-and-new-clients-side-by-side, mqtt-move-a-device-to-mqtt5-from-an-agent, mqtt-move-a-device-to-mqtt5-in-csharp, pop3-move-a-mail-client-to-imap-from-an-agent, pop3-move-a-mail-client-to-imap-in-csharp, tftp-move-a-firmware-fetch-to-http-from-an-agent, tftp-move-a-firmware-fetch-to-http-in-csharp]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/07-moving-a-client-to-another-protocol`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-08 01:35 lane-2: started as author
- 2026-12-08 lane-2: added the `Async` suffix to the Task-returning local functions in all 18 programs, 115 names (for example 9 `StartHost`, 7 `RunCurl`, `CallTool` twice, `Fetch`, `Send`, `Read`, `Publish`, `Subscribe`, `Transfer`, `FetchStatus`, `DrainBody`, and the `Compare...`, `Report...`, `List...` and `Count...` helpers; the `static` and expression-bodied ones too), and renamed every call to match, including the calls inside interpolated strings. No name already ended in `Async`. No member call (`x.Name(`) and no Surl, Curl, .NET or MCP SDK name changed. The local `CallToolAsync` in http-move-uploads-to-s3-from-an-agent and pop3-move-a-mail-client-to-imap-from-an-agent shares its name with `McpClient.CallToolAsync`, but that one is only reached through member access (`host.CallToolAsync`). Chapter 02-11 accepted the same pattern with `SendAsync`, so this lane took that as the precedent. The diff is 419 lines out and 419 in, and each line differs only by the added `Async`. No string literal or output changed. No `recipe.adoc` or `recipe.yml` names these functions, so neither changed. Gates against pins p31, with 83.7 GB free before verify: `lint.py` 0 findings; `verify.py -j 3` verified all 18 (`.rel/verify-0332.log`); `build.py --only` for the 18 keys exited 0 (`.rel/build-0332.log`). `build.py` rewrote the 9 agent recipes' `mcp.json` with CRLF line endings and no content change; they were restored with `git checkout`, so the diff is the `.cs` files alone. The untracked `verified.yml` files were written by `verify.py`. The fourth Acceptance box is left for the runner's fresh reviewer. No defaults taken. Nothing staged or committed.
- 2026-12-08 01:44 lane-2: verify 18 recipes: 18 verified
- 2026-12-08 01:44 lane-2: reflow review of 18 recipes: a separate reviewer run started
- 2026-12-08 01:46 lane-2: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-08 01:46 lane-2: gates passed; done
