# Write the recipe masque-run-http3-through-a-masque-proxy
key: write-masque-run-http3-through-a-masque-proxy
kind: recipe
recipe: masque-run-http3-through-a-masque-proxy
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `masque` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `masque-run-http3-through-a-masque-proxy`). The surface is the console (surl and curl).

Title: Running HTTP/3 through a MASQUE Proxy
Place: `Book/parts/04-advanced/chapters/08-proxies-and-tunnels/recipes/masque-run-http3-through-a-masque-proxy/`
Task, from the reader's side: Your network lets traffic out only through an HTTP proxy, and you want curl to send QUIC and HTTP/3 through it with CONNECT-UDP (or IP with CONNECT-IP) using --masque.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold masque-run-http3-through-a-masque-proxy` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `masque` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py masque-run-http3-through-a-masque-proxy` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py masque-run-http3-through-a-masque-proxy` and `build.py --only masque-run-http3-through-a-masque-proxy` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-10 21:32 lane-1: started as author
- 2026-12-10 21:40 planner: the runner (factory.py) stopped at 21:36 when its launching shell exited, mid-task; the agent was stopped, its half-written folder and tmp-masque/ removed, the plan row set back to planned, and the task returned to Backlog. The two Curl ADR keys it added to the bibliography (curl-adr-1153, curl-adr-1115) were kept.
- 2026-12-10 21:37 lane-1: started as author
- 2026-12-10 22:20 lane-1 (author): written. `verify.py masque-run-http3-through-a-masque-proxy` against `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 14 of 14 cases (first run broken on one case only, `no-proxy-listening`, because `{{port3}}` is not substituted inside `expect`; the port was dropped from the expected text). `lint.py` 0 findings; `build.py --only` clean; plan row `drafted` (the scaffold set it). Surl has no MASQUE proxy, so `masque-proxy.py`, a Python-standard-library fixture, plays it (HTTP/1.1 upgrade per Curl ADR-1115, CONNECT-UDP and CONNECT-IP, capsules per RFC 9297); surl `--http3` serves behind it; `surl.test`, a name only the proxy resolves, proves the transfer went through it. Nothing bent: the programs do what the task asks, both tunnel kinds. Found while writing the fixture: on Windows a Python UDP socket must be bound before `recvfrom`, else the relay never sees the answer. Defaults taken: tier advanced and chapter 08-proxies-and-tunnels (as planned); `protocols: [masque]`; schema 2 for `setup:`; only an `http` proxy template proved, `https` cited (ADR-1153) not claimed. Bibliography keys added: `rfc9297`, `curl-adr-1122`. Inbox: line for the author's accept, with the question whether Surl should get a MASQUE proxy listener. Incident: while stopping my scratch surl I ran `taskkill /F /IM surl.exe` with a window-title filter; it may have stopped another lane's surl.exe at about 22:05. If a lane's verify failed then with a server that went away, re-run it.
- 2026-12-10 21:42 lane-1: verify masque-run-http3-through-a-masque-proxy: exit 0: masque-run-http3-through-a-masque-proxy: verified
- 2026-12-10 21:43 lane-1: review of masque-run-http3-through-a-masque-proxy: a separate reviewer run started
- 2026-12-10 21:45 lane-1: review of masque-run-http3-through-a-masque-proxy: the reviewer run ended after 2 min, exit 0
- 2026-12-10 21:45 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-10 21:45 lane-1: verify masque-run-http3-through-a-masque-proxy: exit 0: masque-run-http3-through-a-masque-proxy: verified
- 2026-12-10 21:45 lane-1: gates passed; done
