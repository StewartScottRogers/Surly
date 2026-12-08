# Name the Task-returning local functions of part 6, retries back off and faults, with the Async suffix (24 recipes)
key: reflow-async-names-06-06-retries-back-off-and-faults
kind: reflow
recipes: [ftp-retry-after-a-refused-login-from-an-agent, ftp-retry-after-a-refused-login-in-csharp, http-assert-a-clients-back-off-schedule, http-catch-a-hook-that-runs-too-long, http-fail-only-the-third-request, http-find-the-fault-that-broke-a-run, http-give-up-within-a-time-budget-from-an-agent, http-give-up-within-a-time-budget-in-csharp, http-retry-a-flaky-endpoint-from-an-agent, http-retry-a-flaky-endpoint-in-csharp, http-tell-a-clean-close-from-a-reset-from-an-agent, http-tell-a-clean-close-from-a-reset-in-csharp, http-tell-transient-from-permanent-errors-from-an-agent, http-tell-transient-from-permanent-errors-in-csharp, http-time-out-a-hanging-server-from-an-agent, http-time-out-a-hanging-server-in-csharp, http-tune-a-retry-policy-by-experiment, smtp-catch-a-duplicate-from-a-lost-reply-from-an-agent, smtp-catch-a-duplicate-from-a-lost-reply-in-csharp, smtp-chaos-test-a-mail-sender, smtp-fail-delivery-for-one-recipient, smtp-resend-after-a-dropped-connection-from-an-agent, smtp-resend-after-a-dropped-connection-in-csharp, surl-count-the-faults-that-fired]
depends: []
status: done
## Why
The author answered Decisions-Inbox 0305 on 2026-12-07: every local function or method of the book's own that returns `Task` or `ValueTask` ends in `Async` (`StartHostAsync`, not `StartHost`), as .NET's naming guidelines say and as the Surl and Curl calls beside them do. About 375 programs in 30 chapters still use the bare name. Book/editorial/log.md, 2026-12-07. Chapter `parts/06-scenarios/chapters/06-retries-back-off-and-faults`.
## Acceptance
- [x] In every C# program (`*.cs`) of the recipes in `recipes:`, each local function or method the program declares that returns `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`, and every call to it is renamed to match; names already ending in `Async` stay; Surl, Curl, .NET and MCP SDK names are never renamed
- [x] Nothing else changes: no other rewrite, behaviour and output unchanged, `recipe.yml` not changed
- [x] `recipe.adoc` updated wherever it names a renamed function, and nowhere else
- [ ] `python3 Book/build/lint.py <keys>`, `python3 Book/build/verify.py <keys>` (every recipe verified) and `python3 Book/build/build.py --only <key> ...` pass; a fresh reviewer accepts
- [x] Stage nothing and commit nothing: the operator commits after the shift
## Log
- 2026-12-07 operator: filed from the author's answer to Decisions-Inbox 0305.
- 2026-12-08 01:05 lane-1: started as author
- 2026-12-08 lane-1 (author): renamed 82 Task-returning local functions in the 24 programs to end in `Async`, with every call and method-group use (e.g. StartHost, RunCurl, CallSurl, FetchStatus, Download, Send, TrySend, GetReportTimed, FindCheapestPolicyThatSucceeds, Fetch in surl-count-the-faults-that-fired). 288 lines changed, *.cs only; every changed line is identical to the old one once the added `Async` is removed, so no string or output changed; lambdas returning ValueTask (hook handlers) are not declared functions and were left alone. No recipe.adoc names a renamed function, so none changed; recipe.yml untouched. mcp.json shows line-ending churn from verify only, no content change. Gates against pins .rel/p31: lint 0 findings; verify 24 of 24 verified (.rel/verify-0331.log); build --only all 24 clean (.rel/build-0331.log). Fresh reviewer left to the runner's review lane (Policy/Gates.md, reflow), so that box is not ticked here. No defaults taken. Nothing staged or committed.
- 2026-12-08 01:33 lane-1: verify 24 recipes: 24 verified
- 2026-12-08 01:33 lane-1: reflow review of 24 recipes: a separate reviewer run started
- 2026-12-08 01:35 lane-1: reflow review written; the reviewer changed 0 recipe(s)
- 2026-12-08 01:35 lane-1: gates passed; done
