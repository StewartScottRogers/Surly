# Revise ohttp-relay-send-a-request-through-oblivious-http: curl now sends a -d body through the relay
key: revise-ohttp-relay-send-a-request-through-oblivious-http-with-a-body
kind: revision
recipe: ohttp-relay-send-a-request-through-oblivious-http
depends: []
status: done
## Why
The recipe was written against Curl v0.4.0-preview.17, which refused `-d` with `--ohttp-relay` as "--ohttp-relay cannot send a form (-F)" (exit 2), so it sends only bodiless requests and says why in a comment. That was filed as item 2 of `Documentation/Bug-Reports/2026-12-10T2315-Curl-bug-report.md` and done as BL-6717, in v0.4.0-preview.18 and so in preview.19, the book's new pin. Probe what preview.19 does first: whether a `-d` body is sealed inside the request and reaches the server behind the gateway.

Change only what the fix changes; keep the recipe's task, title and other cases.
## Acceptance
- [x] A case sends a body with `-d` through the relay and shows the server behind the gateway received it
- [x] The "Left out: ... refuses -d" comment and any prose saying a body cannot be sent are gone
- [x] Each Python stand-in binds without HTTPServer's host-name lookup, as commit 613eea44 did for 30 recipes (after the `from http.server import` line: `import socketserver`, a two-line comment, and `ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind`); without it the stand-in never listens on macOS CI
- [x] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed at the Curl v0.4.0-preview.19 re-pin (`.rel/p34`), for the fixes BL-6717 and BL-6718.
- 2026-12-11 17:07 lane-2: started as author
- 2026-12-11 17:20 lane-2 author: probed Curl v0.4.0-preview.19 (.rel/p34): `-d` with `--ohttp-relay` is sealed and reaches surl (`-X PUT -d` gives 201 and reads back; bare `-d` is a POST, which surl answers 405). Added cases a-body-with-d, a-body-stays-sealed, a-post-is-refused-by-surl; surl now runs `--allow-uploads --allow-anonymous`; removed the "Left out" comment; added the socketserver bind fix to ohttp.py; prose paragraph on bodies. lint 0 findings, verify `verified`, build clean. Review lane's verdict still to come (runner).
  - default taken: `--allow-anonymous` on surl, because `--ohttp-relay` refuses `-u` with Digest (exit 2) and sends only Basic, which surl rejects with 403; not a question for the author.
  - Note for the planner: `--ohttp-relay` cannot send Digest credentials, so a body needing a Digest login cannot go through the relay.
- 2026-12-11 17:13 lane-2: verify ohttp-relay-send-a-request-through-oblivious-http: exit 0: ohttp-relay-send-a-request-through-oblivious-http: verified
- 2026-12-11 17:13 lane-2: review of ohttp-relay-send-a-request-through-oblivious-http: a separate reviewer run started
- 2026-12-11 17:15 lane-2: review of ohttp-relay-send-a-request-through-oblivious-http: the reviewer run ended after 3 min, exit 0
- 2026-12-11 17:15 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 17:15 lane-2: verify ohttp-relay-send-a-request-through-oblivious-http: exit 0: ohttp-relay-send-a-request-through-oblivious-http: verified
- 2026-12-11 17:15 lane-2: gates passed; done
