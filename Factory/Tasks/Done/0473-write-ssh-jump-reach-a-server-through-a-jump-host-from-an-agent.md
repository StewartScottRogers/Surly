# Write the recipe ssh-jump-reach-a-server-through-a-jump-host-from-an-agent
key: write-ssh-jump-reach-a-server-through-a-jump-host-from-an-agent
kind: recipe
recipe: ssh-jump-reach-a-server-through-a-jump-host-from-an-agent
depends: [write-ssh-jump-reach-a-server-through-a-jump-host]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ssh-jump` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `ssh-jump-reach-a-server-through-a-jump-host`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `ssh-jump-reach-a-server-through-a-jump-host` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Reaching a Server through an SSH Jump Host from an Agent
Place: `Book/parts/03-secure-servers/chapters/03-serving-over-ssh/recipes/ssh-jump-reach-a-server-through-a-jump-host-from-an-agent/`
Task, from the reader's side: Your agent must fetch a file from a host it can reach only through an SSH bastion, using curl-mcp with a jump host that surl-mcp serves.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold ssh-jump-reach-a-server-through-a-jump-host-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `ssh-jump` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py ssh-jump-reach-a-server-through-a-jump-host-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py ssh-jump-reach-a-server-through-a-jump-host-from-an-agent` and `build.py --only ssh-jump-reach-a-server-through-a-jump-host-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:42 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded and wrote the recipe (`recipe.yml`, `recipe.adoc`, `through-a-jump-host.cs`; the scaffold's `program.cs` removed). `protocols: [ssh-jump, sftp, http]`; the program calls curl-mcp's `curl` tool with `--ssh-jump` for real. Found: curl-mcp passes `--ssh-jump` through, and starting curl-mcp with `HOME` set to a folder whose `.ssh/known_hosts` trusts the bastion satisfies the key check (no `USERPROFILE` needed). surl-mcp's `start_server` runs an `sftp://` bastion with `--hostkey host_key --user alice:s3cret`, but surl 0.1.18 refuses every `direct-tcpip` channel (Surl ADR-0051), so no fetch through the jump host is possible; the recipe is not bent: the solution is the refusal (`CurlExit 7`, RFC 4254 reason code 1), confirmed from the bastion (`login_judged` alice accepted) and the inside server (no request; answers directly), plus `CurlExit 60` (empty HOME), `67` (wrong password), `2` (no user). Not a question for the inbox: the missing server is Surl request row 1, to which this recipe was added. `lint.py` 0 findings; `verify.py ssh-jump-reach-a-server-through-a-jump-host-from-an-agent` against `.rel/p33` (surl-mcp 0.1.18, curl-mcp 0.4.0-preview.17, ModelContextProtocol.Core 2.4.0, Windows): **verified, 6 of 6 cases pass**; `build.py --only` clean; plan row status `drafted`. Defaults taken: (1) `exit-codes` lists the program's exit 1 and curl's exit codes the claims read (2, 7, 60, 67), the reasonable reading of a metadata field nothing checks; (2) the console twin's See Also is not changed (an author lane must not change another recipe), so the link is one way until a revision task, asked of the planner in the inbox. Inbox line added for the author's accept.
- 2026-12-11 05:47 lane-2: verify ssh-jump-reach-a-server-through-a-jump-host-from-an-agent: exit 0: ssh-jump-reach-a-server-through-a-jump-host-from-an-agent: verified
- 2026-12-11 05:47 lane-2: review of ssh-jump-reach-a-server-through-a-jump-host-from-an-agent: a separate reviewer run started
- 2026-12-11 05:48 lane-2: review of ssh-jump-reach-a-server-through-a-jump-host-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 05:48 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 05:49 lane-2: verify ssh-jump-reach-a-server-through-a-jump-host-from-an-agent: exit 0: ssh-jump-reach-a-server-through-a-jump-host-from-an-agent: verified
- 2026-12-11 05:49 lane-2: gates passed; done
