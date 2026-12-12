# Revise http-listen-on-a-unix-socket-from-an-agent: curl-mcp needs CURL_MCP_SOCKETS for --unix-socket
key: revise-http-listen-on-a-unix-socket-from-an-agent-curl-mcp-sockets
kind: revision
recipe: http-listen-on-a-unix-socket-from-an-agent
depends: []
status: done
## Why
The recipe passed CI on Curl v0.4.0-preview.17 and breaks on preview.19, the book's new pin, in CI run 48881570861 (branch `verify-run/curl-preview-19`, commit 8eab9d11). On every platform, case `solution` gets `failure: PathRefused` from curl-mcp's `curl` tool. Since preview.19 (BL-6729, Curl ADR-1627) `--npipe`, `--unix-socket` and `--abstract-unix-socket` are no longer checked as files under CURL_MCP_ROOT; a socket must be named in `CURL_MCP_SOCKETS` (a PATH-style list, ';' on Windows, exact names or a trailing `*`), even one inside the root, and an unlisted one is refused with PathRefused naming the variable.

Change only what preview.19 changes; keep the recipe's task, title and other cases.
## Acceptance
- [x] `mcp.json` (or the program's server start) sets `CURL_MCP_SOCKETS` to the recipe's socket, and the recipe explains the opt-in and why curl-mcp asks for it
- [x] A case shows an unlisted socket refused with PathRefused naming `CURL_MCP_SOCKETS`
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48881570861 (branch `verify-run/curl-preview-19`, commit 8eab9d11).
- 2026-12-11 17:19 lane-1: started as author
- 2026-12-11 author: on-a-socket.cs now starts curl-mcp with `CURL_MCP_SOCKETS=<socket name as the request writes it>` (the check compares the name as given, not the absolute path; a first try with the absolute path was refused). New cases `unlisted-socket` (variable unset) and `other-socket` (another socket listed) both show PathRefused naming CURL_MCP_SOCKETS; they replace `client-socket-inside-root`, whose claim (root check on the socket path) is no longer true since preview.19. The prose explains the opt-in and shows the `mcp.json` env entry; the generated `mcp.json` lacks it because build.py does not emit it (the npipe recipe, 0471, filed the same note). lint 0 findings, verify.py (.rel/p34) verified, build.py --only clean. No defaults taken needing the inbox. Review box left unticked: the runner's review lane runs next.
- 2026-12-11 17:23 lane-1: verify http-listen-on-a-unix-socket-from-an-agent: exit 0: http-listen-on-a-unix-socket-from-an-agent: verified
- 2026-12-11 17:23 lane-1: review of http-listen-on-a-unix-socket-from-an-agent: a separate reviewer run started
- 2026-12-11 17:25 lane-1: review of http-listen-on-a-unix-socket-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 17:25 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 17:25 lane-1: verify http-listen-on-a-unix-socket-from-an-agent: exit 0: http-listen-on-a-unix-socket-from-an-agent: verified
- 2026-12-11 17:25 lane-1: gates passed; done
