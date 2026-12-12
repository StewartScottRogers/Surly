# Revise ohttp-relay-send-a-request-through-oblivious-http-from-an-agent: curl now sends a -d body through the relay
key: revise-ohttp-relay-send-a-request-through-oblivious-http-from-an-agent-with-a-body
kind: revision
recipe: ohttp-relay-send-a-request-through-oblivious-http-from-an-agent
depends: [revise-ohttp-relay-send-a-request-through-oblivious-http-with-a-body]
status: done
## Why
The recipe was written against Curl v0.4.0-preview.17, which refused `-d` with `--ohttp-relay` as "--ohttp-relay cannot send a form (-F)" (exit 2), so it sends only bodiless requests and says why in a comment. That was filed as item 2 of `Documentation/Bug-Reports/2026-12-10T2315-Curl-bug-report.md` and done as BL-6717, in v0.4.0-preview.18 and so in preview.19, the book's new pin. Probe what preview.19 does first: whether a `-d` body is sealed inside the request and reaches the server behind the gateway.

Change only what the fix changes; keep the recipe's task, title and other cases.
## Acceptance
- [x] A case sends a body through the relay from the agent, as the revised console twin does
- [x] The "Left out: ... refuses -d" comment is gone
- [x] Each Python stand-in binds without HTTPServer's host-name lookup, as commit 613eea44 did for 30 recipes (after the `from http.server import` line: `import socketserver`, a two-line comment, and `ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind`); without it the stand-in never listens on macOS CI
- [x] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed at the Curl v0.4.0-preview.19 re-pin (`.rel/p34`), for the fixes BL-6717 and BL-6718.
- 2026-12-11 17:15 lane-1: started as author
- 2026-12-11 lane-1 author: probed preview.19: a `-d` body with `-X PUT` is sealed and reaches surl-mcp's server (read back as `name=ada`). Added case `a-body-with-d` (scenario `body` in through-the-relay.cs; target started with `--allow-uploads --allow-anonymous` as the console twin does), removed the "Left out" comment, added the `server_bind` fix to the ohttp.py fixture, added `-X`, `-d` to curl-options and a Discussion paragraph. lint 0 findings, verify `verified` (Windows, .rel/p34), build --only clean. review.md not rewritten: the runner's review lane does that. Defaults taken: none.
- 2026-12-11 17:21 lane-1: verify ohttp-relay-send-a-request-through-oblivious-http-from-an-agent: exit 0: ohttp-relay-send-a-request-through-oblivious-http-from-an-agent: verified
- 2026-12-11 17:21 lane-1: review of ohttp-relay-send-a-request-through-oblivious-http-from-an-agent: a separate reviewer run started
- 2026-12-11 17:24 lane-1: review of ohttp-relay-send-a-request-through-oblivious-http-from-an-agent: the reviewer run ended after 3 min, exit 0
- 2026-12-11 17:24 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 17:25 lane-1: verify ohttp-relay-send-a-request-through-oblivious-http-from-an-agent: exit 0: ohttp-relay-send-a-request-through-oblivious-http-from-an-agent: verified
- 2026-12-11 17:25 lane-1: gates passed; done
