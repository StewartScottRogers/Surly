# Write the recipe mldsa-verify-require-a-post-quantum-certificate-from-an-agent
key: write-mldsa-verify-require-a-post-quantum-certificate-from-an-agent
kind: recipe
recipe: mldsa-verify-require-a-post-quantum-certificate-from-an-agent
depends: [write-mldsa-verify-require-a-post-quantum-certificate]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `mldsa-verify` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `mldsa-verify-require-a-post-quantum-certificate`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `mldsa-verify-require-a-post-quantum-certificate` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Requiring a Post-Quantum ML-DSA Certificate from an Agent
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/mldsa-verify-require-a-post-quantum-certificate-from-an-agent/`
Task, from the reader's side: Your agent checks through curl-mcp whether a server presents an ML-DSA certificate chain that verifies.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold mldsa-verify-require-a-post-quantum-certificate-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `mldsa-verify` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py mldsa-verify-require-a-post-quantum-certificate-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py mldsa-verify-require-a-post-quantum-certificate-from-an-agent` and `build.py --only mldsa-verify-require-a-post-quantum-certificate-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:45 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded; wrote `recipe.yml` (8 cases), `program.cs` (surl-mcp `start_server` HTTPS from the console twin's chains, curl-mcp `curl` tool with `--mldsa-verify`, `--no-mldsa-verify`, `--no-sessionid`, `--cacert`, `--ssl-no-revoke`, `-k`, `-sS`) and `recipe.adoc`. `verify.py` against `.rel/p33` on Windows: first run broken (3 cases: the agent's first-line split left a `\r` from curl-mcp's CRLF standard error; fixed with `ReplaceLineEndings`), second run **verified**, 8 of 8. `lint.py` 0 findings; `build.py --only` rendered; plan row status `drafted`. surl serves this fully (no Surl request row); no Curl fault. Defaults taken: the certificate-text and revocation cases left to the console twin; the console twin's See Also not edited (Lanes.md: an author lane must not change another recipe, over the task's "both ways"), so the planner is asked in the inbox for a revision task. Inbox line written.
- 2026-12-11 08:49 lane-2: verify mldsa-verify-require-a-post-quantum-certificate-from-an-agent: exit 0: mldsa-verify-require-a-post-quantum-certificate-from-an-agent: verified
- 2026-12-11 08:49 lane-2: review of mldsa-verify-require-a-post-quantum-certificate-from-an-agent: a separate reviewer run started
- 2026-12-11 08:50 lane-2: review of mldsa-verify-require-a-post-quantum-certificate-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 08:50 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 08:50 lane-2: verify mldsa-verify-require-a-post-quantum-certificate-from-an-agent: exit 0: mldsa-verify-require-a-post-quantum-certificate-from-an-agent: verified
- 2026-12-11 08:50 lane-2: gates passed; done
