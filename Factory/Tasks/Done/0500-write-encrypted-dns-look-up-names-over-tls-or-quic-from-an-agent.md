# Write the recipe encrypted-dns-look-up-names-over-tls-or-quic-from-an-agent
key: write-encrypted-dns-look-up-names-over-tls-or-quic-from-an-agent
kind: recipe
recipe: encrypted-dns-look-up-names-over-tls-or-quic-from-an-agent
depends: [write-encrypted-dns-look-up-names-over-tls-or-quic]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `encrypted-dns` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `encrypted-dns-look-up-names-over-tls-or-quic`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `encrypted-dns-look-up-names-over-tls-or-quic` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Looking Up Host Names over DNS-over-TLS or DNS-over-QUIC from an Agent
Place: `Book/parts/05-new-protocols/chapters/04-lookup-and-data/recipes/encrypted-dns-look-up-names-over-tls-or-quic-from-an-agent/`
Task, from the reader's side: Your agent fetches through curl-mcp with names looked up on an encrypted DNS server that surl-mcp runs.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold encrypted-dns-look-up-names-over-tls-or-quic-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `encrypted-dns` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py encrypted-dns-look-up-names-over-tls-or-quic-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py encrypted-dns-look-up-names-over-tls-or-quic-from-an-agent` and `build.py --only encrypted-dns-look-up-names-over-tls-or-quic-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:26 lane-1: started as author
- 2026-12-11 08:55 lane-1 (author): scaffolded; wrote `look-up-over-encrypted-dns.cs` (MCP SDK 2.4.0), `recipe.yml` (9 cases, protocols [encrypted-dns, dns, http], curl options --dns-over-tls, --dns-over-quic, --cacert, --dns-transport, --dns-json) and `recipe.adoc`. First verify broke 4 cases: given `dns://127.0.0.1:0` with `--dns-transport tls,quic`, surl-mcp binds each transport on its own free port, so `bound_urls` is [DoT, DoQ, http], not [dns, http]; the program now reads each URL, a `separate-ports` case proves it, and the udp,quic refusal case passes a fixed `{{port}}` (it is refused only when both share a port). verify.py against `.rel/p33` (surl-mcp 0.1.18, curl-mcp 0.4.0-preview.17, dotnet 11.0.100), Windows: **verified, 9 of 9**. lint.py: exit 0, one allowed forward reference (the planned C# twin). build.py --only: clean. Plan row already `drafted`. Defaults taken: port 0 with each transport's own URL, not the console twin's one fixed port; `-k` and the no-plain-DNS reset left to the console twin, whose cases prove them (the prose makes no `-k` claim). No Surl request row (surl serves this fully); no Curl fault (`--dns-over-quic` ignoring `--cacert` is documented design, curl-adr-1070). Inbox line added for the author's accept.
- 2026-12-11 08:31 lane-1: verify encrypted-dns-look-up-names-over-tls-or-quic-from-an-agent: exit 0: encrypted-dns-look-up-names-over-tls-or-quic-from-an-agent: verified
- 2026-12-11 08:31 lane-1: review of encrypted-dns-look-up-names-over-tls-or-quic-from-an-agent: a separate reviewer run started
- 2026-12-11 08:32 lane-1: review of encrypted-dns-look-up-names-over-tls-or-quic-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 08:32 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 08:32 lane-1: verify encrypted-dns-look-up-names-over-tls-or-quic-from-an-agent: exit 0: encrypted-dns-look-up-names-over-tls-or-quic-from-an-agent: verified
- 2026-12-11 08:32 lane-1: gates passed; done
