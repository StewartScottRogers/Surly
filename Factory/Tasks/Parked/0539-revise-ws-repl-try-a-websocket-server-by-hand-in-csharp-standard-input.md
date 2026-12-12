# Revise ws-repl-try-a-websocket-server-by-hand-in-csharp: feed the REPL through Curl.Api's own input
key: revise-ws-repl-try-a-websocket-server-by-hand-in-csharp-standard-input
kind: revision
recipe: ws-repl-try-a-websocket-server-by-hand-in-csharp
depends: []
status: parked
## Why
The recipe verified on Curl.Api 0.4.0-preview.19, where the `ws-repl` extension read the process's standard input, so the program started a copy of itself as the client and wrote each line to that copy's stdin. Curl ADR-1633 (BL-6735, preview.20) made extensions read the transfer's own standard input and gave Curl.Api requests none (`Stream.Null`), so on preview.20 every case gets an empty reply and the client exits with an unhandled exception (CI run 48944375801). Filed as `Documentation/Bug-Reports/2026-12-12T0110-Curl-bug-report.md`: a `CurlRequest` member for the standard input, and a clean end with no input.

When a Curl.Api release has the member: drive the session through it in one process (the second copy of the program is then not needed), and keep the five scenarios and their claims.
## Acceptance
- [ ] The program feeds the REPL through the new Curl.Api member, with no second process
- [ ] `recipe.yml` claims match the program; lint, verify and build pass; a fresh review accepts
## Log
- 2026-12-12 01:15 planner (interactive): filed parked, waiting on the Curl report 2026-12-12T0110.
