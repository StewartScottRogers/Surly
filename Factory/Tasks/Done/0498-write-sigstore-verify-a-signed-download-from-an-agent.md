# Write the recipe sigstore-verify-a-signed-download-from-an-agent
key: write-sigstore-verify-a-signed-download-from-an-agent
kind: recipe
recipe: sigstore-verify-a-signed-download-from-an-agent
depends: [write-sigstore-verify-a-signed-download]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `sigstore` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `sigstore-verify-a-signed-download`). The surface is an agent (C# on the MCP SDK driving surl-mcp and curl-mcp). It is the mcp twin of `sigstore-verify-a-signed-download` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Verifying a Download Signed with Sigstore from an Agent
Place: `Book/parts/04-advanced/chapters/10-checking-what-a-download-delivered/recipes/sigstore-verify-a-signed-download-from-an-agent/`
Task, from the reader's side: Your agent downloads a release through curl-mcp and accepts it only when its Sigstore bundle names the expected signer.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold sigstore-verify-a-signed-download-from-an-agent` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `sigstore` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py sigstore-verify-a-signed-download-from-an-agent` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py sigstore-verify-a-signed-download-from-an-agent` and `build.py --only sigstore-verify-a-signed-download-from-an-agent` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 08:26 lane-1: started as author
- 2026-12-11 lane-1 (author): scaffolded with plan.py; wrote `recipe.yml` (schema 2, surface mcp, 5 cases), `recipe.adoc` and the agent program `fetch-signed.cs` (MCP SDK 2.4.0, surl-mcp `start_server`/`put_file`, curl-mcp `curl` tool with all four `--sigstore-*` options). Fixtures `fulcio-root.pem` and `tool-2.4.1.bin.sigstore.json` copied unchanged from the console twin. `verify.py sigstore-verify-a-signed-download-from-an-agent` against `.rel/p33`: **verified**, 5 of 5 (Windows; curl-mcp 0.4.0, surl-mcp 0.1.18, dotnet 11.0.101). First run was broken on two cases only because the cases share a folder and the solution's file was already there; fixed by giving the two refusal scenarios their own `-o` names, not by changing a claim. `lint.py` clean but for the allowed forward reference to the planned `sigstore-verify-a-signed-download-in-csharp`; `build.py --only` clean; plan row `drafted`. Surl serves this fully (no Surl request row); no Curl fault. Defaults taken: download straight to the release's name since curl writes nothing until every check passes; only the first `standardError` line printed (the rest is TLS advice, twin case `exit-60-advice`); wrong issuer, other root, log time, forged signature, unreadable files and 404 left to the console twin's cases. Inbox line added for the author's accept.
- 2026-12-11 08:29 lane-1: verify sigstore-verify-a-signed-download-from-an-agent: exit 0: sigstore-verify-a-signed-download-from-an-agent: verified
- 2026-12-11 08:29 lane-1: review of sigstore-verify-a-signed-download-from-an-agent: a separate reviewer run started
- 2026-12-11 08:30 lane-1: review of sigstore-verify-a-signed-download-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 08:30 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 08:30 lane-1: verify sigstore-verify-a-signed-download-from-an-agent: exit 0: sigstore-verify-a-signed-download-from-an-agent: verified
- 2026-12-11 08:30 lane-1: gates passed; done
