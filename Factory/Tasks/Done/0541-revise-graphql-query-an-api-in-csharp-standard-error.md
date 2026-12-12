# Revise graphql-query-an-api-in-csharp: read the GraphQL error lines through CurlRequest.StandardError
key: revise-graphql-query-an-api-in-csharp-standard-error
kind: revision
recipe: graphql-query-an-api-in-csharp
depends: []
status: done
## Why
Through Curl v0.4.0-preview.20 the graphql extension wrote its `GraphQL error:` lines to the process's `Console.Error`, so `query-the-api.cs` swapped `Console.SetError` to a `StringWriter` while it sent. Curl v0.4.0-preview.22 sends hooks' error lines to the transfer's own error writer (BL-6737, Curl ADR-1635), which Curl.Api takes from the new `CurlRequest.StandardError` (`TextWriter?`; null means nowhere; BL-6738, Curl ADR-1636). So `Console.Error` gets nothing now: cases `errors-fail-the-test` and `error-with-a-path` exit 0 where they claim 1, on Linux, macOS and Windows (CI run 48981453746).

Set `StandardError = listing` on the `CurlRequest` and remove the `Console.SetError` swap and its comment; say in the prose that the request carries its own error writer. Keep every case's claims as they are.
## Acceptance
- [x] The program reads the error lines through `CurlRequest.StandardError`; no `Console.SetError`
- [ ] All cases pass with their claims unchanged; lint, verify (source `.rel/p36/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-12 07:25 planner (interactive): filed from CI run 48981453746 on the preview.22 re-pin.
- 2026-12-12 07:16 lane-1: started as author
- 2026-12-12 lane-1 author: set StandardError = listing on the CurlRequest; removed the Console.SetError swap; recipe.yml header comment and recipe.adoc prose now say the request carries its own error writer (claims unchanged). lint clean; verify (.rel/p36) verified; build --only clean. No defaults taken. Review lane still to accept.
- 2026-12-12 07:19 lane-1: verify graphql-query-an-api-in-csharp: exit 0: graphql-query-an-api-in-csharp: verified
- 2026-12-12 07:19 lane-1: review of graphql-query-an-api-in-csharp: a separate reviewer run started
- 2026-12-12 07:21 lane-1: review of graphql-query-an-api-in-csharp: the reviewer run ended after 2 min, exit 0
- 2026-12-12 07:21 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-12 07:21 lane-1: verify graphql-query-an-api-in-csharp: exit 0: graphql-query-an-api-in-csharp: verified
- 2026-12-12 07:21 lane-1: gates passed; done
