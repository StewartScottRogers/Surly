# Write the recipe vm-socket-fetch-between-a-virtual-machine-and-its-host
key: write-vm-socket-fetch-between-a-virtual-machine-and-its-host
kind: recipe
recipe: vm-socket-fetch-between-a-virtual-machine-and-its-host
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `vm-socket` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `vm-socket-fetch-between-a-virtual-machine-and-its-host`). The surface is the console (surl and curl).

Title: Fetching between a Virtual Machine and Its Host
Place: `Book/parts/01-foundations/chapters/09-choosing-where-surl-listens/recipes/vm-socket-fetch-between-a-virtual-machine-and-its-host/`
Task, from the reader's side: A service inside a virtual machine listens on a vsock or Hyper-V socket with no network configured, and you want curl on the host to reach it with --vm-socket.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold vm-socket-fetch-between-a-virtual-machine-and-its-host` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `vm-socket` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py vm-socket-fetch-between-a-virtual-machine-and-its-host` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py vm-socket-fetch-between-a-virtual-machine-and-its-host` and `build.py --only vm-socket-fetch-between-a-virtual-machine-and-its-host` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 21:05 lane-2: started as author
- 2026-12-10 21:50 lane-2 (author): scaffolded with `plan.py scaffold` (it set the plan row to `drafted`); wrote `recipe.yml` (8 cases) and `recipe.adoc`. Found: surl 0.1.18 has no vsock or Hyper-V listener, but on Windows 11 a non-admin process can listen on a Hyper-V socket in the loopback partition (`HV_GUID_LOOPBACK`), and the pinned curl reaches it with `--vm-socket loopback:<GUID>` and exchanges HTTP (measured; ADR-1109 says the same). So the guest service is a fixture, `hv-relay.ps1`, relaying to surl's TCP port, and the recipe says so; nothing was bent. vsock is unproved here (Windows has no AF_VSOCK; the `host:<port>` case claims only the exit 7 on Windows). Added `curl-adr-1109` to the bibliography. Defaults taken: tier and chapter as planned; socket-opening cases `platforms: [windows]`; parse refusals unrestricted (ADR-1109 refuses them before any socket opens); service GUID from the port in Microsoft's vsock template; well-known names in the Discussion only where a case proves them. Gates: `lint.py <key>` 0 findings; `verify.py <key>` (`.rel/p33`, windows) **verified**, 8/8 pass (solution, host-and-port-are-only-names, nothing-listening, no-vsock-on-windows, not-an-address, no-wildcard, not-with-unix-socket, tls-runs-over-the-socket); `build.py --only <key>` clean. Inbox line written with the questions (a Surl vsock/Hyper-V listener; a Linux vsock_loopback CI job). Review lane still to run.
- 2026-12-10 21:09 lane-2: verify vm-socket-fetch-between-a-virtual-machine-and-its-host: exit 0: vm-socket-fetch-between-a-virtual-machine-and-its-host: verified
- 2026-12-10 21:09 lane-2: review of vm-socket-fetch-between-a-virtual-machine-and-its-host: a separate reviewer run started
- 2026-12-10 21:11 lane-2: review of vm-socket-fetch-between-a-virtual-machine-and-its-host: the reviewer run ended after 2 min, exit 0
- 2026-12-10 21:11 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-10 21:11 lane-2: verify vm-socket-fetch-between-a-virtual-machine-and-its-host: exit 0: vm-socket-fetch-between-a-virtual-machine-and-its-host: verified
- 2026-12-10 21:11 lane-2: gates passed; done
