# Write the recipe mldsa-verify-require-a-post-quantum-certificate-in-csharp
key: write-mldsa-verify-require-a-post-quantum-certificate-in-csharp
kind: recipe
recipe: mldsa-verify-require-a-post-quantum-certificate-in-csharp
depends: [write-mldsa-verify-require-a-post-quantum-certificate]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `mldsa-verify` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `mldsa-verify-require-a-post-quantum-certificate`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `mldsa-verify-require-a-post-quantum-certificate` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Requiring a Post-Quantum ML-DSA Certificate in C#
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/mldsa-verify-require-a-post-quantum-certificate-in-csharp/`
Task, from the reader's side: Your C# test checks Curl.Api accepts an ML-DSA certificate chain and refuses an RSA one when ML-DSA is required.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the open Surl request: the newest `*-Surl-bug-report.md` directly in `Documentation/Bug-Reports/` (start one named `<yyyy-mm-ddThhmm>-Surl-bug-report.md` if there is none), unless it, or the handed-over request `Documentation/Bug-Reports/Completed/2026-12-10T2320-Surl-bug-report.md`, already has it. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold mldsa-verify-require-a-post-quantum-certificate-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `mldsa-verify` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py mldsa-verify-require-a-post-quantum-certificate-in-csharp` was run against the pinned programs (source `.rel/p34/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py mldsa-verify-require-a-post-quantum-certificate-in-csharp` and `build.py --only mldsa-verify-require-a-post-quantum-certificate-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:35 planner: parked without a run. Curl.Api 0.4.0-preview.17 has no way to switch on an extension option (tasks 0427 to 0443 found it; Documentation/Bug-Reports/2026-12-11T0530-Curl-bug-report.md). Back to Backlog when a Curl.Api release has it.
- 2026-12-11 planner: back to Backlog after the re-pin to Curl v0.4.0-preview.19 (`.rel/p34`), with fresh tries; the earlier failures are relabelled. Curl.Api 0.4.0-preview.19 has `CurlRequest.ExtensionOptions`, an ordered list of (option name, value) pairs named as `curl --extended-help` names them (value null for a flag), validated as the command line does, with every hook catalogue wired in `CurlClient.Create` (BL-6724, Curl ADR-1625); hooks also see the request's `--resolve`/`--connect-to`, client certificates and SSH trust (BL-6726).
- 2026-12-11 16:45 lane-1: started as author
- 2026-12-11 lane-1 (author): written. Scaffolded; recipe.yml with 9 cases, program.cs, recipe.adoc. `lint.py` 0 findings; `verify.py` verified on Windows against `.rel/p34` (Surl 0.1.18, Curl.Api 0.4.0-preview.19); `build.py --only` clean; plan row already `drafted`. Surl has no ML-DSA and needs none: Surl.Api serves openssl-made chains in process. Curl.Api's `SessionIdCache = false` is `--no-sessionid` and makes the ML-DSA chain work on Windows; the default fails with SEC_E_INVALID_TOKEN (case system-tls-on-windows). Default taken: the console recipe's case `no-mldsa-verify-turns-it-off` was tried here and dropped: `ExtensionOptions` with `no-mldsa-verify` fails with `FailedInit: option --no-mldsa-verify: is unknown`; the Discussion says so and no case claims otherwise. Curl fault for the planner, in the inbox. Not edited: the console and agent twins' See Also (another recipe's files).
- 2026-12-11 16:54 lane-1: verify mldsa-verify-require-a-post-quantum-certificate-in-csharp: exit 0: mldsa-verify-require-a-post-quantum-certificate-in-csharp: verified
- 2026-12-11 16:54 lane-1: review of mldsa-verify-require-a-post-quantum-certificate-in-csharp: a separate reviewer run started
- 2026-12-11 16:55 lane-1: review of mldsa-verify-require-a-post-quantum-certificate-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-11 16:55 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 16:55 lane-1: verify mldsa-verify-require-a-post-quantum-certificate-in-csharp: exit 0: mldsa-verify-require-a-post-quantum-certificate-in-csharp: verified
- 2026-12-11 16:55 lane-1: gates passed; done
