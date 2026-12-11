# Write the recipe wireguard-fetch-through-a-wireguard-tunnel-in-csharp
key: write-wireguard-fetch-through-a-wireguard-tunnel-in-csharp
kind: recipe
recipe: wireguard-fetch-through-a-wireguard-tunnel-in-csharp
depends: [write-wireguard-fetch-through-a-wireguard-tunnel]
status: parked
## Why
ADR-0023: every protocol has at least one triplet of recipes. `wireguard` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `wireguard-fetch-through-a-wireguard-tunnel`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `wireguard-fetch-through-a-wireguard-tunnel` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Fetching through a WireGuard Tunnel without Admin Rights in C#
Place: `Book/parts/04-advanced/chapters/08-proxies-and-tunnels/recipes/wireguard-fetch-through-a-wireguard-tunnel-in-csharp/`
Task, from the reader's side: Your C# job must reach a service on a WireGuard network from a CI runner with no administrator rights, and you want Curl.Api to carry the tunnel itself.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold wireguard-fetch-through-a-wireguard-tunnel-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `wireguard` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py wireguard-fetch-through-a-wireguard-tunnel-in-csharp` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py wireguard-fetch-through-a-wireguard-tunnel-in-csharp` and `build.py --only wireguard-fetch-through-a-wireguard-tunnel-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:38 lane-1: started as author
- 2026-12-11 lane-1 (author): PARKED, decision-pending. Found, from the pinned sources (.rel/p33, Curl 3e981616e1 = v0.4.0-preview.17, Surl 5d6d81c42 = v0.1.18): Curl.Api cannot carry a WireGuard tunnel. `--wireguard` (Curl ADR-1159) is a connection and resolver hook in `Curl.Extension.WireGuard`, registered in `ExtensionConnectionHookCatalogue` and `ExtensionResolverHookCatalogue`, which only the console `curl` wires in (`Hosts/Curl/Curl.Console/CurlComposition.cs`). Curl.Api's `CurlClient.Create` gives its engine transfer hooks only (`ExtensionTransferHooksFor`), `ApplyExtensionOptions` forwards nothing but `CurlRequest.Dns`, `Curl.Api.xml` names no WireGuard member, `CurlNetworkOptions` has no tunnel property, and Libcurl (`CurlGlobal`, plain `ManagedCurlEngine()`) has no extensions. Calling the extension's public implementation types (`WireGuardConfigurationParser`, `TcpConnection`) would not be Curl.Api carrying the tunnel. The console twin is verified (Windows, 12/12 cases), so the gap is Curl.Api's alone. The task and ADR-0023 item 4 cannot be met in C#; a recipe showing only the absence would be bent to fit. Default taken (as for 0427, 0428 and 0429): no recipe written, nothing scaffolded, plan row left `planned`; verify.py, lint.py and build.py --only have no recipe to run. Surl request item 10 extended to name this recipe (the peer as a Surl.Api listener). Curl fault (Curl.Api lacks `--wireguard`'s twin) and the question (park until Curl.Api has it, or let the triplet stand on console and agent) written to Factory/Decisions-Inbox.md for the planner; the agent twin looks possible, as curl-mcp lists `wireguard`.
- 2026-12-11 04:41 lane-1: verify wireguard-fetch-through-a-wireguard-tunnel-in-csharp: exit 0: (no output)
- 2026-12-11 04:41 lane-1: failed: gate build_one: python3 Book/build/build.py --only wireguard-fetch-through-a-wireguard-tunnel-in-csharp exited 1 --only: no recipe named wireguard-fetch-through-a-wireguard-tunnel-in-csharp 
- 2026-12-11 04:41 lane-2: started as author
- 2026-12-11 lane-2 (author): re-checked and still PARKED, decision-pending. .rel/p33 is still the newest pin; no Curl.Api or Libcurl source or XML doc in it names WireGuard (only curl-mcp ships `Curl.Extension.WireGuard`), so lane-1's finding stands. The build_one gate failure is expected: no recipe was scaffolded, on purpose. Default taken (the same as lane-1's): no recipe, plan row left `planned`. The inbox entry (0430) and Surl request item 10 are already there, so neither was added again. The task waits for the author's answer: park until Curl.Api has a WireGuard option, or let the triplet stand on the console and agent recipes.
- 2026-12-11 04:41 lane-2: verify wireguard-fetch-through-a-wireguard-tunnel-in-csharp: exit 0: (no output)
- 2026-12-11 04:41 lane-2: failed: gate build_one: python3 Book/build/build.py --only wireguard-fetch-through-a-wireguard-tunnel-in-csharp exited 1 --only: no recipe named wireguard-fetch-through-a-wireguard-tunnel-in-csharp 
- 2026-12-11 04:41 lane-2: parked after 2 failed tries; the next lane takes the next ready task
