# Write the recipe ssh-jump-reach-a-server-through-a-jump-host-in-csharp
key: write-ssh-jump-reach-a-server-through-a-jump-host-in-csharp
kind: recipe
recipe: ssh-jump-reach-a-server-through-a-jump-host-in-csharp
depends: [write-ssh-jump-reach-a-server-through-a-jump-host]
status: parked
## Why
ADR-0023: every protocol has at least one triplet of recipes. `ssh-jump` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `ssh-jump-reach-a-server-through-a-jump-host`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `ssh-jump-reach-a-server-through-a-jump-host` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Reaching a Server through an SSH Jump Host in C#
Place: `Book/parts/03-secure-servers/chapters/03-serving-over-ssh/recipes/ssh-jump-reach-a-server-through-a-jump-host-in-csharp/`
Task, from the reader's side: Your C# deployment check reaches an internal server through an SSH jump host, and in its test you want Curl.Api to go through a Surl.Api SSH server as the bastion.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold ssh-jump-reach-a-server-through-a-jump-host-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `ssh-jump` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py ssh-jump-reach-a-server-through-a-jump-host-in-csharp` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py ssh-jump-reach-a-server-through-a-jump-host-in-csharp` and `build.py --only ssh-jump-reach-a-server-through-a-jump-host-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:36 lane-1: started as author
- 2026-12-11 lane-1 (author): PARKED, decision-pending. Found, from the pinned sources (.rel/p33, Curl 3e981616e1 = v0.4.0-preview.17, Surl 5d6d81c42 = v0.1.18): Curl.Api cannot reach a server through an SSH jump host. `--ssh-jump` (Curl ADR-1167) is a connection hook in `Curl.Extension.SshJump`, registered in `ExtensionConnectionHookCatalogue`, which only the console `curl` wires in (`Hosts/Curl/Curl.Console/CurlComposition.cs`). Curl.Api's `CurlClient.Create` gives its engine transfer hooks only (`ExtensionTransferHooksFor`), `ApplyExtensionOptions` forwards nothing but `CurlRequest.Dns`, `CurlSshOptions` has no jump property, and Libcurl (`CurlGlobal`, plain `ManagedCurlEngine()`) has no extensions. Surl.Api 0.1.18 also refuses every `direct-tcpip` channel (reason code 1, `SshConnectionProtocol.cs`) with no opt-in, so no case could show a jump that works. The task and ADR-0023 item 4 cannot be met in C#; a recipe showing only the absence would be bent to fit. Default taken (as for 0427 and 0428): no recipe written, nothing scaffolded, plan row left `planned`; verify.py, lint.py and build.py --only have no recipe to run. Surl request item 1 extended to name this recipe (the opt-in as a `SurlServerOptions` property). Curl fault (Curl.Api lacks `--ssh-jump`'s twin) and the question (park until both programs have it, or let the triplet stand on console and agent) written to Factory/Decisions-Inbox.md for the planner; the agent twin (0473) looks possible, as curl-mcp lists `ssh-jump`.
- 2026-12-11 04:38 lane-1: verify ssh-jump-reach-a-server-through-a-jump-host-in-csharp: exit 0: (no output)
- 2026-12-11 04:38 lane-1: failed: gate build_one: python3 Book/build/build.py --only ssh-jump-reach-a-server-through-a-jump-host-in-csharp exited 1 --only: no recipe named ssh-jump-reach-a-server-through-a-jump-host-in-csharp 
- 2026-12-11 04:38 lane-2: started as author
- 2026-12-11 lane-2 (author): re-checked lane-1's park against the same pins (.rel/p33 is still the newest; no re-pin). `grep` of the pinned sources finds `SshJump`/`ssh-jump`/`JumpHost` only in `Curl.Extension.SshJump`, the extension catalogues and curl-mcp's `McpExtensionOptionPathTable`; nothing in Curl.Api or Libcurl. Surl.Api 0.1.18 still refuses `direct-tcpip`. So the finding stands and no recipe is written (the task would be bent to fit). Default taken: stay parked, decision-pending; nothing scaffolded, plan row left `planned`. The inbox line (Decisions-Inbox.md, 0429) and Surl request item 1 are already there, so nothing new was added. The build_one gate failure ("no recipe named ...") is expected for a park, not a fault: lint, verify and build have no recipe to run until the author answers.
- 2026-12-11 04:38 lane-2: verify ssh-jump-reach-a-server-through-a-jump-host-in-csharp: exit 0: (no output)
- 2026-12-11 04:38 lane-2: failed: gate build_one: python3 Book/build/build.py --only ssh-jump-reach-a-server-through-a-jump-host-in-csharp exited 1 --only: no recipe named ssh-jump-reach-a-server-through-a-jump-host-in-csharp 
- 2026-12-11 04:38 lane-2: parked after 2 failed tries; the next lane takes the next ready task
