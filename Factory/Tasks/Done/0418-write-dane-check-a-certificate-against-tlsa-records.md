# Write the recipe dane-check-a-certificate-against-tlsa-records
key: write-dane-check-a-certificate-against-tlsa-records
kind: recipe
recipe: dane-check-a-certificate-against-tlsa-records
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `dane` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `dane-check-a-certificate-against-tlsa-records`). The surface is the console (surl and curl).

Title: Checking a Server Certificate against DANE TLSA Records
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/dane-check-a-certificate-against-tlsa-records/`
Task, from the reader's side: Your domain publishes TLSA records signed with DNSSEC, and you want curl to refuse a certificate they do not match, with --dane.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold dane-check-a-certificate-against-tlsa-records` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `dane` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py dane-check-a-certificate-against-tlsa-records` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py dane-check-a-certificate-against-tlsa-records` and `build.py --only dane-check-a-certificate-against-tlsa-records` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 02:44 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded; recipe written. Found: `curl --dane <resolver host[:port]>` (Curl ADR-1156) runs after curl accepts the chain, looks up `_<port>._tcp.<host>` TLSA through the named resolver and validates it from the IANA root trust anchors built into curl, never trusting AD; no other trust anchor can be given, so no local server can make a record "secure" and the accepting side cannot be proved. surl's `dns://` listener plays the resolver; it refuses `TLSA` by name in a zone (exit 37) but serves the RFC 3597 form `TYPE52`, and a wildcard owner `*._tcp.www` covers the run-time port. 8 cases: solution (exit 60, "gave no usable answer"), without `--dane` (0), record served, `-k` still refused (60), resolver not there (60), IP-named server not looked up (0), bad resolver value (60), surl TLSA-by-name (37). `verify.py dane-check-a-certificate-against-tlsa-records` with `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, all 8 pass. `lint.py` 0 findings; `build.py --only` rendered. Plan row is `drafted`. Defaults taken: tier, chapter and title as planned; `protocols: [dane]`; schema 2 (needed for `setup:`); placeholder all-zero digest in the record (it cannot be validated anyway); the accepting side stated from ADR-1156 only, not claimed (question in the inbox, as the task's "programs do not do what the task needs" path). Bibliography gained `rfc3597`, `curl-adr-1156`. Surl request row 19 added (TLSA by name in zone files). No Curl fault found: refusing an unvalidatable answer with exit 60 is what ADR-1156 decides. Proposed line and question appended to `Factory/Decisions-Inbox.md`.
- 2026-12-11 02:57 lane-1: verify dane-check-a-certificate-against-tlsa-records: exit 0: dane-check-a-certificate-against-tlsa-records: verified
- 2026-12-11 02:57 lane-1: review of dane-check-a-certificate-against-tlsa-records: a separate reviewer run started
- 2026-12-11 02:59 lane-1: review of dane-check-a-certificate-against-tlsa-records: the reviewer run ended after 2 min, exit 0
- 2026-12-11 02:59 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 02:59 lane-1: verify dane-check-a-certificate-against-tlsa-records: exit 0: dane-check-a-certificate-against-tlsa-records: verified
- 2026-12-11 02:59 lane-1: gates passed; done
