# Write the recipe npipe-fetch-over-a-named-pipe
key: write-npipe-fetch-over-a-named-pipe
kind: recipe
recipe: npipe-fetch-over-a-named-pipe
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `npipe` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `npipe-fetch-over-a-named-pipe`). The surface is the console (surl and curl).

Title: Fetching over a Windows Named Pipe
Place: `Book/parts/01-foundations/chapters/09-choosing-where-surl-listens/recipes/npipe-fetch-over-a-named-pipe/`
Task, from the reader's side: Your Windows service answers HTTP on a named pipe, not a port, and you want curl to reach it with --npipe, the way --unix-socket reaches a socket file.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold npipe-fetch-over-a-named-pipe` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `npipe` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py npipe-fetch-over-a-named-pipe` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py npipe-fetch-over-a-named-pipe` and `build.py --only npipe-fetch-over-a-named-pipe` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 20:54 lane-1: started as author
- 2026-12-10 lane-1 (author): scaffolded with plan.py; wrote recipe.yml (7 cases) and recipe.adoc; added curl-adr-1021 and curl-adr-1055 to the bibliography. Found: surl 0.1.18 has no named-pipe listener, so the fixture `pipe-relay.ps1` (PowerShell 7) creates `\\.\pipe\surly-<port>` and relays it to `surl --directory site` on TCP; `through-a-pipe.sh` starts it and runs `curl --npipe` for real. The script, not the case, writes the pipe path: msys sh started from cmd halves `\\` inside quotes, so no one quoting works in verify, run.sh and run.ps1 alike (tested all three). ADR-1021's exit 4 for https over a pipe is out of date (ADR-1055 layers TLS over the pipe); the pin gives exit 35 against plain-HTTP surl, and the case claims that. `verify.py npipe-fetch-over-a-named-pipe` against `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 7/7 cases (solution, host-and-port-are-only-names, no-such-pipe, not-a-pipe-path, no-forward-slashes, not-with-unix-socket, tls-runs-over-the-pipe). `lint.py` exit 0 (two forward references to the planned C# and agent siblings); `build.py --only` clean; generated run.ps1 and run.sh both run from a temp copy and print the file. Plan row `drafted`. Defaults taken: tier and chapter as planned; every case `platforms: [windows]` (Linux/macOS behaviour unproved, not claimed); relay fixture in place of a surl pipe listener (the task's allowance). Inbox: the accept, and whether Surl should get a named-pipe listener. Program tasks: none (no fault found; the missing surl listener is a feature question, inboxed).
- 2026-12-10 21:02 lane-1: verify npipe-fetch-over-a-named-pipe: exit 0: npipe-fetch-over-a-named-pipe: verified
- 2026-12-10 21:02 lane-1: review of npipe-fetch-over-a-named-pipe: a separate reviewer run started
- 2026-12-10 21:05 lane-1: review of npipe-fetch-over-a-named-pipe: the reviewer run ended after 3 min, exit 0
- 2026-12-10 21:05 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-10 21:05 lane-1: verify npipe-fetch-over-a-named-pipe: exit 0: npipe-fetch-over-a-named-pipe: verified
- 2026-12-10 21:05 lane-1: gates passed; done
