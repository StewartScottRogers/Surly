# Write the recipe encrypted-dns-look-up-names-over-tls-or-quic-in-csharp
key: write-encrypted-dns-look-up-names-over-tls-or-quic-in-csharp
kind: recipe
recipe: encrypted-dns-look-up-names-over-tls-or-quic-in-csharp
depends: [write-encrypted-dns-look-up-names-over-tls-or-quic]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `encrypted-dns` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `encrypted-dns-look-up-names-over-tls-or-quic`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `encrypted-dns-look-up-names-over-tls-or-quic` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Looking Up Host Names over DNS-over-TLS or DNS-over-QUIC in C#
Place: `Book/parts/05-new-protocols/chapters/04-lookup-and-data/recipes/encrypted-dns-look-up-names-over-tls-or-quic-in-csharp/`
Task, from the reader's side: Your C# test resolves the names Curl.Api fetches through a Surl.Api DNS-over-TLS server, so the test controls where each name points.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold encrypted-dns-look-up-names-over-tls-or-quic-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `encrypted-dns` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py encrypted-dns-look-up-names-over-tls-or-quic-in-csharp` was run against the pinned programs (source `.rel/p34/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py encrypted-dns-look-up-names-over-tls-or-quic-in-csharp` and `build.py --only encrypted-dns-look-up-names-over-tls-or-quic-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:35 planner: parked without a run. Curl.Api 0.4.0-preview.17 has no way to switch on an extension option (tasks 0427 to 0443 found it; Documentation/Bug-Reports/2026-12-11T0530-Curl-bug-report.md). Back to Backlog when a Curl.Api release has it.
- 2026-12-11 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.19 (`.rel/p34`), with fresh tries; the earlier failures are relabelled. Curl.Api 0.4.0-preview.19 has `CurlRequest.ExtensionOptions`, an ordered list of (option name, value) pairs named as `curl --extended-help` names them (value null for a flag), validated as the command line does, with every hook catalogue wired in `CurlClient.Create` (BL-6724, Curl ADR-1625); hooks also see the request's `--resolve`/`--connect-to`, client certificates and SSH trust (BL-6726).
- 2026-12-11 16:10 lane-1: started as author
- 2026-12-11 lane-1: done. `program.cs` + 6 cases (solution, insecure, untrusted, not-in-zone, quic-ignores-trust, one-resolver). `verify.py` against `.rel/p34` (Surl 0.1.18, Curl.Api 0.4.0-preview.19): verified. `lint.py` 0 findings; `build.py --only` clean; plan row `drafted`. Found: the DoT extension reads the request's trust as a certificate file, so `CertificateAuthorityBlob` does not work and the program writes `SelfSignedCertificatePem` to a temp file; DoQ ignores trust as on the console. No Surl server missing, no Curl fault. No defaults taken. Inbox line added.
- 2026-12-11 16:13 lane-1: verify encrypted-dns-look-up-names-over-tls-or-quic-in-csharp: exit 0: encrypted-dns-look-up-names-over-tls-or-quic-in-csharp: verified
- 2026-12-11 16:13 lane-1: review of encrypted-dns-look-up-names-over-tls-or-quic-in-csharp: a separate reviewer run started
- 2026-12-11 16:14 lane-1: review of encrypted-dns-look-up-names-over-tls-or-quic-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-11 16:14 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 16:15 lane-1: verify encrypted-dns-look-up-names-over-tls-or-quic-in-csharp: exit 0: encrypted-dns-look-up-names-over-tls-or-quic-in-csharp: verified
- 2026-12-11 16:15 lane-1: gates passed; done
