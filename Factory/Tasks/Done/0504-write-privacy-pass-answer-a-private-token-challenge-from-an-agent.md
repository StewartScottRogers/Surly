# Write the recipe privacy-pass-answer-a-private-token-challenge-from-an-agent
key: write-privacy-pass-answer-a-private-token-challenge-from-an-agent
kind: recipe
recipe: privacy-pass-answer-a-private-token-challenge-from-an-agent
depends: [write-privacy-pass-answer-a-private-token-challenge]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `privacy-pass` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `privacy-pass-answer-a-private-token-challenge`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `privacy-pass-answer-a-private-token-challenge` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Answering a Privacy Pass Challenge from an Agent
Place: `Book/parts/03-secure-servers/chapters/01-requiring-a-login/recipes/privacy-pass-answer-a-private-token-challenge-from-an-agent/`
Task, from the reader's side: Your agent meets a Privacy Pass challenge and must get past it through curl-mcp with a token from a named issuer.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold privacy-pass-answer-a-private-token-challenge-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `privacy-pass` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py privacy-pass-answer-a-private-token-challenge-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py privacy-pass-answer-a-private-token-challenge-from-an-agent` and `build.py --only privacy-pass-answer-a-private-token-challenge-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:37 lane-1: started as author
- 2026-12-11 lane-1 (author): drafted `privacy-pass-answer-a-private-token-challenge-from-an-agent` with `plan.py scaffold`. surl-mcp 0.1.18 has no Privacy Pass origin or issuer; Surl request row 18 already names "its C# and agent twins", so no row added. The origin and issuer are the console twin's `privacy-pass-stand-in.py`, changed only to pass the requests it lets through to a surl server the agent starts with surl-mcp `start_server` (address in `upstream.txt`). The agent program `answer-the-challenge.cs` (MCP SDK 2.4.0) runs `--privacy-pass` through curl-mcp's `curl` tool; `transfer` has no field for it (a case shows its 401 comes back as an answer). `verify.py privacy-pass-answer-a-private-token-challenge-from-an-agent` against `.rel/p33` (curl-mcp 0.4.0-preview.17, surl-mcp 0.1.18, Windows): **verified, 13 of 13 cases pass**. `lint.py` clean but for the allowed forward reference to the planned C# twin; `build.py --only` clean. Plan row status was already `drafted`. Defaults taken: tier, chapter and title as planned; surl placed behind the stand-in origin, as the DPoP agent twin does; `-i`, the unreachable issuer (exit 7) and `--extended-help` left to the console twin, whose cases prove them. No Curl fault found; the programs do what the task needs. Inbox line added for the author's accept.
- 2026-12-11 08:42 lane-1: verify privacy-pass-answer-a-private-token-challenge-from-an-agent: exit 0: privacy-pass-answer-a-private-token-challenge-from-an-agent: verified
- 2026-12-11 08:42 lane-1: review of privacy-pass-answer-a-private-token-challenge-from-an-agent: a separate reviewer run started
- 2026-12-11 08:43 lane-1: review of privacy-pass-answer-a-private-token-challenge-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-11 08:43 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 08:44 lane-1: verify privacy-pass-answer-a-private-token-challenge-from-an-agent: exit 0: privacy-pass-answer-a-private-token-challenge-from-an-agent: verified
- 2026-12-11 08:44 lane-1: gates passed; done
