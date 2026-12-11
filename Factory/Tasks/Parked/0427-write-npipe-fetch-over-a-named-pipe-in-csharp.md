# Write the recipe npipe-fetch-over-a-named-pipe-in-csharp
key: write-npipe-fetch-over-a-named-pipe-in-csharp
kind: recipe
recipe: npipe-fetch-over-a-named-pipe-in-csharp
depends: [write-npipe-fetch-over-a-named-pipe]
status: parked
## Why
ADR-0023: every protocol has at least one triplet of recipes. `npipe` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `npipe-fetch-over-a-named-pipe`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `npipe-fetch-over-a-named-pipe` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Fetching over a Windows Named Pipe in C#
Place: `Book/parts/01-foundations/chapters/09-choosing-where-surl-listens/recipes/npipe-fetch-over-a-named-pipe-in-csharp/`
Task, from the reader's side: Your C# test calls a service that listens on a Windows named pipe, and you want Curl.Api to send its requests through the pipe.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold npipe-fetch-over-a-named-pipe-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `npipe` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py npipe-fetch-over-a-named-pipe-in-csharp` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py npipe-fetch-over-a-named-pipe-in-csharp` and `build.py --only npipe-fetch-over-a-named-pipe-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:31 lane-1: started as author
- 2026-12-11 lane-1 (author): PARKED, decision-pending. Found, from the pinned sources (.rel/p33, Curl 3e981616e1 = v0.4.0-preview.17): Curl.Api has no way to run a transfer over a named pipe. `--npipe` is an extension connection hook (Curl ADR-1021); Curl.Api forwards extension options only from `CurlRequest.Dns` (`CurlClient.ApplyExtensionOptions`), `CurlNetworkOptions` has `UnixSocketPath`/`AbstractUnixSocket` but no pipe, `CurlClientOptions` and `CurlClient.Create` expose no hook, and Libcurl carries no extension options. The console curl (twin verified 7/7 on 2026-12-10) and curl-mcp (`McpExtensionOptionPathTable` lists `npipe`) do have it. So neither the task nor ADR-0023 item 4 can be met in C#, and a recipe showing only the absence would be bent to fit. Default taken: no recipe written, nothing scaffolded, plan row left `planned`; verify.py not run (no recipe to run). Surl request item 8 extended to name this recipe (a Surl.Api pipe listener). Curl fault (Curl.Api lacks `--npipe`'s twin) and the question (park until a Curl.Api release, or let the triplet stand on console and agent) written to Factory/Decisions-Inbox.md for the planner.
- 2026-12-11 04:33 lane-1: verify npipe-fetch-over-a-named-pipe-in-csharp: exit 0: (no output)
- 2026-12-11 04:33 lane-1: failed: gate build_one: python3 Book/build/build.py --only npipe-fetch-over-a-named-pipe-in-csharp exited 1 --only: no recipe named npipe-fetch-over-a-named-pipe-in-csharp 
- 2026-12-11 04:33 lane-2: started as author
- 2026-12-11 lane-2 (author): re-checked lane-1's park against `.rel/p33` and it still holds, so the task stays PARKED (decision-pending) with no recipe written. Further evidence: `ExtensionConnectionHookCatalogue`, where `--npipe`'s `NamedPipeConnectionHook` is registered, is used only by `Hosts/Curl/Curl.Console/CurlComposition.cs`. Curl.Api's `CurlClient.Create` wires transfer hooks only (`ExtensionTransferHooksFor`), and `ApplyExtensionOptions` forwards nothing except `CurlRequest.Dns`. So even setting `EasyOptions.ExtensionOptions["npipe"]` through a public `ICurlEngine` would hit no connection hook. Default taken: the same as lane-1's (nothing scaffolded; plan row stays `planned`; verify.py has no recipe to run, and build.py's `--only` fails for the same reason). I added no new inbox line because lane-1's entry (inbox line 169: the Curl.Api fault for the planner and the question) already covers this. Surl request item 8 already names this recipe. Acceptance boxes left unticked except the parking one.
- 2026-12-11 04:34 lane-2: verify npipe-fetch-over-a-named-pipe-in-csharp: exit 0: (no output)
- 2026-12-11 04:34 lane-2: failed: gate build_one: python3 Book/build/build.py --only npipe-fetch-over-a-named-pipe-in-csharp exited 1 --only: no recipe named npipe-fetch-over-a-named-pipe-in-csharp 
- 2026-12-11 04:34 lane-2: parked after 2 failed tries; the next lane takes the next ready task
