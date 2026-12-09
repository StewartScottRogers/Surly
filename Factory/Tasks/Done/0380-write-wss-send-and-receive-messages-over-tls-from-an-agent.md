# Write the recipe wss-send-and-receive-messages-over-tls-from-an-agent
key: write-wss-send-and-receive-messages-over-tls-from-an-agent
kind: recipe
recipe: wss-send-and-receive-messages-over-tls-from-an-agent
depends: [write-wss-send-and-receive-messages-over-tls]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `wss` had none, so `Book/editorial/plan.yml` plans this row in batch-17 (triplet `wss-send-and-receive-messages-over-tls`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `wss-send-and-receive-messages-over-tls` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Sending and Receiving WebSocket Messages over TLS from an Agent
Place: `Book/parts/03-secure-servers/chapters/02-serving-over-tls/recipes/wss-send-and-receive-messages-over-tls-from-an-agent/`
Task, from the reader's side: Your agent opens a wss:// connection through curl-mcp to a server surl-mcp started, sends one message and reports the reply.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold wss-send-and-receive-messages-over-tls-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `wss` in `protocols`, and its steps use that scheme for real (ADR-0023 item 4)
- [x] Every claim is a case in `recipe.yml`; `verify.py wss-send-and-receive-messages-over-tls-from-an-agent` was run against the pinned programs (source `.rel/p31/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py wss-send-and-receive-messages-over-tls-from-an-agent` and `build.py --only wss-send-and-receive-messages-over-tls-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-09 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-17.
- 2026-12-09 10:31 lane-1: started as author
- 2026-12-09 author lane: wrote the recipe (3 cases: trusted, untrusted exit 60, insecure -k). verify.py against .rel/p31: verified. lint.py 0 findings; build.py --only clean; plan row drafted. Defaults taken: tier secure-servers, chapter 02-serving-over-tls (as planned); curl tool rather than transfer (needs -T and -m); no no-echo case. Twins do not link back (not mine to edit). Inbox line added.
- 2026-12-09 10:33 lane-1: verify wss-send-and-receive-messages-over-tls-from-an-agent: exit 0: wss-send-and-receive-messages-over-tls-from-an-agent: verified
- 2026-12-09 10:33 lane-1: review of wss-send-and-receive-messages-over-tls-from-an-agent: a separate reviewer run started
- 2026-12-09 10:34 lane-1: review of wss-send-and-receive-messages-over-tls-from-an-agent: the reviewer run ended after 1 min, exit 0
- 2026-12-09 10:34 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-09 10:34 lane-1: verify wss-send-and-receive-messages-over-tls-from-an-agent: exit 0: wss-send-and-receive-messages-over-tls-from-an-agent: verified
- 2026-12-09 10:34 lane-1: gates passed; done
