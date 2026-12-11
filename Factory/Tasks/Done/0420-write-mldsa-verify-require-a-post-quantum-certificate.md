# Write the recipe mldsa-verify-require-a-post-quantum-certificate
key: write-mldsa-verify-require-a-post-quantum-certificate
kind: recipe
recipe: mldsa-verify-require-a-post-quantum-certificate
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `mldsa-verify` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `mldsa-verify-require-a-post-quantum-certificate`). The surface is the console (surl and curl).

Title: Requiring a Post-Quantum ML-DSA Certificate
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/mldsa-verify-require-a-post-quantum-certificate/`
Task, from the reader's side: You are moving to post-quantum certificates, and you want curl to accept only a chain signed with ML-DSA, with --mldsa-verify.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold mldsa-verify-require-a-post-quantum-certificate` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `mldsa-verify` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py mldsa-verify-require-a-post-quantum-certificate` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py mldsa-verify-require-a-post-quantum-certificate` and `build.py --only mldsa-verify-require-a-post-quantum-certificate` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 03:09 lane-1: started as author
- 2026-12-11 03:58 lane-1 (author): scaffolded and wrote `recipe.yml` (schema 2, 9 cases, 3 surl servers: ML-DSA chain, RSA chain, forged leaf) and `recipe.adoc`; added `curl-adr-1126` and `curl-adr-0140` to the bibliography. `lint.py` 0 findings; `verify.py mldsa-verify-require-a-post-quantum-certificate` against `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 9 of 9 pass, run twice in a row; `build.py --only` clean; plan row `drafted`.
  Found: on Windows curl's default TLS path (Schannel) cannot read an ML-DSA-signed certificate, exit 35 with `SEC_E_INVALID_TOKEN`, even with `-k`, so `--mldsa-verify` alone can only refuse. `--no-sessionid` (an ADR-0140 row) sends the connection through Curl's hand-built TLS client, which verifies the chain and runs the check. Default taken: `--no-sessionid` on every curl, said in the prose, and a Windows-only case records the exit 35. Default taken (which program): Curl fault, written in the inbox for the planner. Also found: surl on Windows does not send a root beside a leaf it signed, and ADR-1126 checks an ML-DSA signature only against an issuer the server sent, so the root is RSA and the topmost certificate sent is the ML-DSA intermediate. No Surl server was missing, so no row was added to the Surl request.
  Note: the first verify run hung, my own regex `(.*\n)*` under `re.S` backtracking; fixed to `.*?`. A second run, started after the first was killed mid-way, failed the chain with `schannel: error 0x00000008`; not reproduced in two later clean runs (store entries from my runs removed from `Cert:\CurrentUser\CA` at the end). openssl 3.5 or later is needed for the setup; only Windows has been run.
- 2026-12-11 03:37 lane-1: verify mldsa-verify-require-a-post-quantum-certificate: exit 0: mldsa-verify-require-a-post-quantum-certificate: verified
- 2026-12-11 03:37 lane-1: review of mldsa-verify-require-a-post-quantum-certificate: a separate reviewer run started
- 2026-12-11 03:40 lane-1: review of mldsa-verify-require-a-post-quantum-certificate: the reviewer run ended after 3 min, exit 0
- 2026-12-11 03:40 lane-1: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 03:40 lane-1: verify mldsa-verify-require-a-post-quantum-certificate: exit 0: mldsa-verify-require-a-post-quantum-certificate: verified
- 2026-12-11 03:40 lane-1: gates passed; done
