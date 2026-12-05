# Decisions inbox

Questions the factory took a default on, for the author to answer whenever he likes. Answer by writing a line under the question; the planner turns each answer into a revision task and moves the question to Answered. An unanswered question never stops anything.

## Open

- **revise-http-check-logins-against-ldap-2026-12-04 (0232):** should the mechanic change `solution_servers` in `Book/build/recipes.py` to also start the servers that a chosen server's command points at? Today it keeps only servers whose ports the solution's command names, so a server that depends on another can be printed without it. The review of this recipe says `ldap-check-logins-against-a-directory` has the same omission (not checked by this lane). Default taken (decision-pending): this recipe's solution now also reads the directory's control endpoint, so both servers are printed and run; `Book/build/` and the sibling are unchanged, and no factory task was written, since an author lane cannot write one.

- **steady-http-download-many-files-in-parallel-in-csharp (0011):** is Curl at fault for not keeping to `MaxConnectionsPerHost` connections? With `Surly.Curl.Api` 0.4.0-preview.8 and 51 requests on one client, caps up to 5 opened exactly that many connections; caps 6, 7 and 8 opened about 12, 18 and 21. libcurl would be expected to reuse them (not compared against upstream). A cause I infer from the threshold of 5, and did not confirm in the source, is an idle-connection cache of 5. Default taken: the recipe now caps at 4 and a case (`equal-cap-opens-more`) records the churn; no program task filed, since an author lane cannot file one. Should a verifier file it on the Curl board? If Curl changes this, that case will break and the recipe gets revised. The console and agent siblings were not examined.

- **revise-ftp-abort-from-a-progress-callback (0234):** Curl fault, for a verifier to record. During a held `RETR`, `Surly.Libcurl` 0.4.0-preview.8 gives the transfer-info callback `dltotal` 0, though the size was already asked with `SIZE`; the review's probe of upstream libcurl 8.22.0 got 1000000 (not re-run by this lane). Default taken (decision-pending): "A failing case: program or book" says the program, so `solution` and `called-during-the-hold` now claim libcurl's `0 of 1000000 bytes` and the recipe stays broken until Curl is fixed. An author lane cannot write `Factory/Faults.yml`, so no program task is filed yet: it needs an entry (`program: curl`) and `verify.py --program-tasks`. Should the recipe instead claim the port's `0 of 0` and only describe the difference?

## Answered

- **program-task-pointers-in-git (0006), ADR-0012:** accept? Program-task pointers move from `verified.yml` (never committed, so known only to the machine that filed) to the committed `Factory/Program-Tasks.yml`, written only by `verify.py`; a pointer is removed when its recipe passes again. Default taken: proposed as written.
  - 2026-12-02 author: "accept 0012". ADR-0012 accepted as written; no revision task needed.
- **runner-runs-every-gate (0003), Gates.md:** the factory gate said a factory task may change only `Factory/` and `Book/build/`, but `Lanes.md` lets the mechanic change the templates and decision records, and the same gate asks for a decision record. Default taken: the gate now also allows `Book/templates/` and `Documentation/Planning/Decisions/` ("Conflicting instructions": the two policy files agree with the wider reading). Keep it?
  - 2026-12-02 author: "keep". The factory gate keeps the wider paths; no revision task needed.
- **program-task-writer (0002), ADR-0011:** accept the design? A verifier lane's judgment goes in `Factory/Faults.yml`; `verify.py --program-tasks <Curl> <Surl>` files each task with the board's own `task-board.ps1 new` and records it as `program_tasks` in `verified.yml`. Default taken: proposed as written.
  - 2026-12-02 author: "accept 0011". ADR-0011 accepted as written; no revision task needed.
