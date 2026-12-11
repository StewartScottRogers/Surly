# Write the recipe vm-socket-fetch-between-a-virtual-machine-and-its-host-in-csharp
key: write-vm-socket-fetch-between-a-virtual-machine-and-its-host-in-csharp
kind: recipe
recipe: vm-socket-fetch-between-a-virtual-machine-and-its-host-in-csharp
depends: [write-vm-socket-fetch-between-a-virtual-machine-and-its-host]
status: parked
## Why
ADR-0023: every protocol has at least one triplet of recipes. `vm-socket` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `vm-socket-fetch-between-a-virtual-machine-and-its-host`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `vm-socket-fetch-between-a-virtual-machine-and-its-host` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Fetching between a Virtual Machine and Its Host in C#
Place: `Book/parts/01-foundations/chapters/09-choosing-where-surl-listens/recipes/vm-socket-fetch-between-a-virtual-machine-and-its-host-in-csharp/`
Task, from the reader's side: Your C# host-side test talks to a service in a guest virtual machine over a vsock or Hyper-V socket, and you want Curl.Api to send its requests over it.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [ ] `python3 Book/build/plan.py scaffold vm-socket-fetch-between-a-virtual-machine-and-its-host-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [ ] The recipe names `vm-socket` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [ ] Every claim is a case in `recipe.yml`; `verify.py vm-socket-fetch-between-a-virtual-machine-and-its-host-in-csharp` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [ ] `lint.py vm-socket-fetch-between-a-virtual-machine-and-its-host-in-csharp` and `build.py --only vm-socket-fetch-between-a-virtual-machine-and-its-host-in-csharp` clean; the plan row's status is `drafted`
- [ ] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 04:34 lane-1: started as author
- 2026-12-11 lane-1 (author): PARKED, decision-pending. Curl.Api 0.4.0-preview.17 (`.rel/p33`) has no way to send a request over a vsock or Hyper-V socket: `CurlClient.ApplyExtensionOptions` forwards extension options only from `CurlRequest.Dns`; `ExtensionTransferHooksFor` is internal; `CurlNetworkOptions` (XML docs and source checked) has `UnixSocketPath`/`AbstractUnixSocket` but nothing for `vm-socket`; no `VirtualMachineSocket` reference anywhere under `Hosts/Api` or `Hosts/Libcurl`. The console `curl` and `curl-mcp` do reach it. The task and ADR-0023 item 4 cannot be met honestly, so the recipe is not bent to fit: nothing scaffolded, no verify run (no recipe to verify), plan row left `planned`. Defaults taken: park rather than write an absence-only recipe (as 0427 `npipe` did); the Surl request's existing row 9 (vsock/Hyper-V listener) extended to name this recipe and a Surl.Api property, not a new row. Question and the Curl fault for the planner to file (a `CurlNetworkOptions` VM-socket option) are in `Factory/Decisions-Inbox.md`.
- 2026-12-11 04:35 lane-1: verify vm-socket-fetch-between-a-virtual-machine-and-its-host-in-csharp: exit 0: (no output)
- 2026-12-11 04:35 lane-1: failed: gate build_one: python3 Book/build/build.py --only vm-socket-fetch-between-a-virtual-machine-and-its-host-in-csharp exited 1 --only: no recipe named vm-socket-fetch-between-a-virtual-machine-and-its-host-in-csharp 
- 2026-12-11 04:35 lane-2: started as author
- 2026-12-11 lane-2 (author): PARKED again, decision-pending; lane-1's finding re-checked and stands. Pins unchanged (`.rel/p33`, Curl.Api 0.4.0-preview.17). `Curl.Api.xml` in the pinned package lists every `CurlNetworkOptions` property: `UnixSocketPath` and `AbstractUnixSocket` are there, nothing for a VM, vsock or Hyper-V socket; the only extension-option paths are `CurlClient.ApplyExtensionOptions`/`AcceptsExtensionOptions` fed by `CurlDnsOptions.ToExtensionOptions`. So Curl.Api cannot send over `--vm-socket`, and the recipe is not bent to fit: nothing scaffolded, plan row left `planned`, so `verify.py` (exit 0, no output) and `build.py --only` (no recipe of that name) have nothing to read; the build gate cannot pass while parked. Default taken: no new inbox line, as lane-1's (Decisions-Inbox, 0428) already carries the question and the Curl fault for the planner; Surl request row 9 already names this recipe. The runner should move this task to `Parked/`, as 0427 (`npipe`) was.
- 2026-12-11 04:36 lane-2: verify vm-socket-fetch-between-a-virtual-machine-and-its-host-in-csharp: exit 0: (no output)
- 2026-12-11 04:36 lane-2: failed: gate build_one: python3 Book/build/build.py --only vm-socket-fetch-between-a-virtual-machine-and-its-host-in-csharp exited 1 --only: no recipe named vm-socket-fetch-between-a-virtual-machine-and-its-host-in-csharp 
- 2026-12-11 04:36 lane-2: parked after 2 failed tries; the next lane takes the next ready task
