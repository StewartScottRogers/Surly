# Write the recipe certificate-transparency-require-a-logged-certificate-from-an-agent
key: write-certificate-transparency-require-a-logged-certificate-from-an-agent
kind: recipe
recipe: certificate-transparency-require-a-logged-certificate-from-an-agent
depends: [write-certificate-transparency-require-a-logged-certificate]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `certificate-transparency` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `certificate-transparency-require-a-logged-certificate`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `certificate-transparency-require-a-logged-certificate` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Requiring a Certificate Logged in Certificate Transparency from an Agent
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/certificate-transparency-require-a-logged-certificate-from-an-agent/`
Task, from the reader's side: Your agent fetches through curl-mcp only from servers whose certificates carry a valid Signed Certificate Timestamp.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold certificate-transparency-require-a-logged-certificate-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `certificate-transparency` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py certificate-transparency-require-a-logged-certificate-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py certificate-transparency-require-a-logged-certificate-from-an-agent` and `build.py --only certificate-transparency-require-a-logged-certificate-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:45 lane-2: started as author
- 2026-12-11 09:05 lane-2 (author): scaffolded with `plan.py scaffold`; wrote `recipe.yml`, `program.cs` and `recipe.adoc`. The agent starts a surl-mcp `start_server` over HTTPS with the console twin's chains (`logged.pem` with the SCT, `unlogged.pem` without) and runs `--require-sct` (with `--cacert`, `--ssl-no-revoke`, `-k`, `-sS`) through curl-mcp's `curl` tool; curl-mcp accepts the extension option and confines the log list to `CURL_MCP_ROOT`. `certificate-transparency` is in `protocols`. `verify.py certificate-transparency-require-a-logged-certificate-from-an-agent` with `.rel/p33/env.sh` sourced (Windows, surl-mcp 0.1.18, curl-mcp 0.4.0-preview.17, dotnet 11.0.101): **verified, 7 of 7 cases pass**. `lint.py` 0 findings; `build.py --only` clean; plan row status `drafted` (set by the scaffold). The programs do what the task needs: no Surl request row (surl serves the chain as any other), no Curl fault. Defaults taken: (1) the `openssl x509 -text` SCT case and the missing-value exit 2 case are left to the console twin, whose cases prove them; (2) the console twin's See Also is not changed, since Policy/Lanes.md forbids an author lane changing another recipe, over the task's "both ways" (Policy over a task); the inbox asks the planner for a revision task to add the link. Inbox line written for the author's accept.
- 2026-12-11 08:49 lane-2: verify certificate-transparency-require-a-logged-certificate-from-an-agent: exit 0: certificate-transparency-require-a-logged-certificate-from-an-agent: verified
- 2026-12-11 08:49 lane-2: review of certificate-transparency-require-a-logged-certificate-from-an-agent: a separate reviewer run started
- 2026-12-11 08:51 lane-2: review of certificate-transparency-require-a-logged-certificate-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 08:51 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 08:51 lane-2: verify certificate-transparency-require-a-logged-certificate-from-an-agent: exit 0: certificate-transparency-require-a-logged-certificate-from-an-agent: verified
- 2026-12-11 08:51 lane-2: gates passed; done
