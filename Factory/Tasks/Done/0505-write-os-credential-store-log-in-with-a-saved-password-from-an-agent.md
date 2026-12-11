# Write the recipe os-credential-store-log-in-with-a-saved-password-from-an-agent
key: write-os-credential-store-log-in-with-a-saved-password-from-an-agent
kind: recipe
recipe: os-credential-store-log-in-with-a-saved-password-from-an-agent
depends: [write-os-credential-store-log-in-with-a-saved-password]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `os-credential-store` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `os-credential-store-log-in-with-a-saved-password`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `os-credential-store-log-in-with-a-saved-password` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Logging In with a Password from the System Credential Store from an Agent
Place: `Book/parts/03-secure-servers/chapters/01-requiring-a-login/recipes/os-credential-store-log-in-with-a-saved-password-from-an-agent/`
Task, from the reader's side: Your agent must log in to a server through curl-mcp without ever seeing the password, which is kept in the system credential store.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold os-credential-store-log-in-with-a-saved-password-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `os-credential-store` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py os-credential-store-log-in-with-a-saved-password-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py os-credential-store-log-in-with-a-saved-password-from-an-agent` and `build.py --only os-credential-store-log-in-with-a-saved-password-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:40 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded and wrote the recipe (`recipe.yml`, `recipe.adoc`, `log-in-from-the-store.cs`; the scaffold's `program.cs` removed). `protocols: [os-credential-store]`; the program calls curl-mcp's `curl` tool with `--user-from-keychain` for real. Found by probe: curl-mcp passes `--user-from-keychain` through to curl (unsaved name: exitCode 67, "No credential named ... in the Windows Credential Manager"), and curl-mcp started with `CURL_EXTENSIONS=0` refuses the option itself (failure kind `PathRefused`). 8 cases: solution (Digest from the saved credential, 200, password not in the tool's answer), no-login 401, wrong saved password 401, `-u` before and after overridden, unsaved name exit 67 before connecting, Basic in clear 403, extensions off `PathRefused`. `verify.py os-credential-store-log-in-with-a-saved-password-from-an-agent` against `.rel/p33` (surl-mcp 0.1.18, curl-mcp 0.4.0-preview.17, ModelContextProtocol.Core 2.4.0, Windows): **verified, 8 of 8 cases pass** on the first run. `lint.py` 0 findings; `build.py --only` clean; plan row status `drafted` (set by scaffold). Credential store checked clean afterwards. No Surl server lacking (surl-mcp `start_server --user` is the server), no Curl fault. Defaults taken: (1) cases that read the store are Windows-only, as in the console twin (CI keychains cannot be counted on); no-login and extensions-off run everywhere; (2) saving the credential is the test's step (cmdkey in the program), not an agent tool call, since neither host has a tool to write the store; (3) the console twin's See Also is not changed (an author lane must not change another recipe), so the link is one way until a revision task, asked of the planner in the inbox. Inbox line added for the author's accept. Review lane still to run.
- 2026-12-11 08:43 lane-1: verify os-credential-store-log-in-with-a-saved-password-from-an-agent: exit 0: os-credential-store-log-in-with-a-saved-password-from-an-agent: verified
- 2026-12-11 08:43 lane-1: review of os-credential-store-log-in-with-a-saved-password-from-an-agent: a separate reviewer run started
- 2026-12-11 08:45 lane-1: review of os-credential-store-log-in-with-a-saved-password-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 08:45 lane-1: the reviewer changed recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-11 08:45 lane-1: verify os-credential-store-log-in-with-a-saved-password-from-an-agent: exit 0: os-credential-store-log-in-with-a-saved-password-from-an-agent: verified
- 2026-12-11 08:45 lane-1: gates passed; done
