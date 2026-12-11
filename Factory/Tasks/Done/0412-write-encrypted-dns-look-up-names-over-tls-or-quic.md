# Write the recipe encrypted-dns-look-up-names-over-tls-or-quic
key: write-encrypted-dns-look-up-names-over-tls-or-quic
kind: recipe
recipe: encrypted-dns-look-up-names-over-tls-or-quic
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `encrypted-dns` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `encrypted-dns-look-up-names-over-tls-or-quic`). The surface is the console (surl and curl).

Title: Looking Up Host Names over DNS-over-TLS or DNS-over-QUIC
Place: `Book/parts/05-new-protocols/chapters/04-lookup-and-data/recipes/encrypted-dns-look-up-names-over-tls-or-quic/`
Task, from the reader's side: Your network blocks plain DNS, and you want every host name curl looks up to go to a DNS-over-TLS or DNS-over-QUIC server, a surl DNS server here, with --dns-over-tls or --dns-over-quic.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold encrypted-dns-look-up-names-over-tls-or-quic` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `encrypted-dns` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py encrypted-dns-look-up-names-over-tls-or-quic` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py encrypted-dns-look-up-names-over-tls-or-quic` and `build.py --only encrypted-dns-look-up-names-over-tls-or-quic` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 01:54 lane-2: started as author
- 2026-12-11 02:40 lane-2 (author): written in the scaffolded folder. Probed by hand first: surl serves DoT and DoQ (`--dns-transport tls,quic`, one port number); `--dns-over-tls` works with `--cacert` or `-k`; `--dns-over-quic` fails with exit 6 under `--cacert` and `-k` alike, while `dns://` with `--dns-transport quic --cacert` gets an answer from the same listener. Cause, from the Curl source and decision records: the DoQ hook builds an empty `TlsClientOptions` (system trust store only); ADR-1070 kept curl's TLS options out of both resolvers and ADR-1353 brought them back for DoT only. Not bent: the Solution is DoT; DoQ's listener is proven through `dns://`, and the `--dns-over-quic` refusal is two cases and a paragraph telling the reader to use it only with a system-trusted certificate. Curl fault written in `Factory/Decisions-Inbox.md` for the planner to file. No Surl server missing, so no row in the Surl request. verify.py (pinned `.rel/p33`, windows): **verified**, 12 of 12 cases pass. lint.py: exit 0, two findings, both forward references to the planned `-in-csharp` and `-from-an-agent` siblings (allowed). build.py --only: rendered. Plan row already `drafted` (set by scaffold). Proposal line in the inbox. Defaults taken: tier, chapter and title as planned; `protocols: [encrypted-dns, dns, http]`; schema 2 for `setup:`; bibliography gained `curl-adr-1070` and `curl-adr-1353`; a failing-in-Curl behaviour written as a case of today's exit code (program, not book: ADR-1353 makes the DoT/DoQ difference a gap), decision-pending in the inbox.
- 2026-12-11 01:59 lane-2: verify encrypted-dns-look-up-names-over-tls-or-quic: exit 0: encrypted-dns-look-up-names-over-tls-or-quic: verified
- 2026-12-11 01:59 lane-2: review of encrypted-dns-look-up-names-over-tls-or-quic: a separate reviewer run started
- 2026-12-11 02:00 lane-2: review of encrypted-dns-look-up-names-over-tls-or-quic: the reviewer run ended after 1 min, exit 0
- 2026-12-11 02:00 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 02:00 lane-2: verify encrypted-dns-look-up-names-over-tls-or-quic: exit 0: encrypted-dns-look-up-names-over-tls-or-quic: verified
- 2026-12-11 02:00 lane-2: gates passed; done
