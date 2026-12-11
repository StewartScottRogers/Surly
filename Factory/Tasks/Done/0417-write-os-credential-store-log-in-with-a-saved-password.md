# Write the recipe os-credential-store-log-in-with-a-saved-password
key: write-os-credential-store-log-in-with-a-saved-password
kind: recipe
recipe: os-credential-store-log-in-with-a-saved-password
depends: []
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `os-credential-store` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `os-credential-store-log-in-with-a-saved-password`). The surface is the console (surl and curl).

Title: Logging In with a Password from the System Credential Store
Place: `Book/parts/03-secure-servers/chapters/01-requiring-a-login/recipes/os-credential-store-log-in-with-a-saved-password/`
Task, from the reader's side: You don't want a password on the command line or in a script, and you want curl to take it from Windows Credential Manager, the macOS keychain or libsecret with --user-from-keychain.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold os-credential-store-log-in-with-a-saved-password` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `os-credential-store` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py os-credential-store-log-in-with-a-saved-password` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py os-credential-store-log-in-with-a-saved-password` and `build.py --only os-credential-store-log-in-with-a-saved-password` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 02:39 lane-2: started as author
- 2026-12-11 lane-2 (author): wrote `os-credential-store-log-in-with-a-saved-password`. verify.py against `.rel/p33` (Surl v0.1.18, Curl v0.4.0-preview.17, windows): **verified**, 8 cases, all pass; lint.py 0 findings; build.py --only clean; plan row `drafted`. Solution: `surl --directory site --user alice:s3cret` (Surl's own Digest login, so no stand-in and no row in the Surl request), and `with-a-saved-password.sh`, a fixture that saves the credential with `cmdkey /generic:`, runs `curl -sS --digest --user-from-keychain surly-<port>`, and deletes it on exit (store checked empty after the runs). Claimed: login with the saved credential; 401 with no login; a wrongly saved password is sent (401, exit 0); the saved credential replaces `-u` before or after it; an unsaved name is exit 67 `No credential named ...` before connecting (port 1 would be 7); Basic in clear refused 403; `CURL_EXTENSIONS=0` makes the option unknown, exit 2. Defaults taken: tier, chapter and title as planned; `protocols: [os-credential-store]`; schema 1; every case that reads a store is `platforms: [windows]` (only Windows runs locally and a CI runner's keychain or Secret Service cannot be counted on), the macOS keychain and libsecret named in prose from ADR-1144 only; the writer guide's "never change the machine's settings" read as allowing a throwaway, port-named credential deleted in the same run, since the feature cannot be shown otherwise (question in the inbox). Bibliography gained `ms-cmdkey`. No fact sheet added (an author lane may not change `editorial/facts/`). No Curl fault found: behaviour matches ADR-1144.
- 2026-12-11 02:43 lane-2: verify os-credential-store-log-in-with-a-saved-password: exit 0: os-credential-store-log-in-with-a-saved-password: verified
- 2026-12-11 02:43 lane-2: review of os-credential-store-log-in-with-a-saved-password: a separate reviewer run started
- 2026-12-11 02:44 lane-2: review of os-credential-store-log-in-with-a-saved-password: the reviewer run ended after 1 min, exit 0
- 2026-12-11 02:44 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 02:44 lane-2: verify os-credential-store-log-in-with-a-saved-password: exit 0: os-credential-store-log-in-with-a-saved-password: verified
- 2026-12-11 02:44 lane-2: gates passed; done
