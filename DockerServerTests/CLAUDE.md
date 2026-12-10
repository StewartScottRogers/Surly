# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working in this folder.

## What this folder is

This workspace is the `DockerServerTests/` folder of the Surly monorepo. It was its own repository, `Curl.ThirdPartyReview`, until 2026-12-05 (ADR-0015); the folder was then `Curl.ThirdPartyReview/`, `ThirdPartyReview/` from ADR-0017, and `DockerServerTests/` from ADR-0026. Commit to Surly, and touch nothing outside the folder. The Surly repository is public, so a report or a file here is public once pushed.

A fitness-review workspace, not a codebase. It tests https://github.com/StewartScottRogers/Curl
(a C# / .NET 10 drop-in port of curl) against the original C curl. Reviews run repeatedly over
weeks; each run produces exactly one Markdown report in `reports/`. The user copies that report
into the .NET Curl repo, where its AI turns each finding into a remediation task.

- `reports/` holds one report per run. Never edit or overwrite an earlier report, except a wording change the user asks for.
- `reports/Done/` holds reports already handed to the .NET Curl repo. Moving a report there, or deleting one, is the user's call, not the agent's.
- `RunClaude.cmd` launches Claude Code here. `hrdrClaudeNative.cmd` does the same in a herdr pane, in the `Surly` workspace; run from outside a Surly checkout, it first clones Surly into `%USERPROFILE%\Surly`.
- `data/` is the cipher MCP session database, written in the folder Claude starts in (here, or Surly's root). It is git-ignored in both places. Do not read, edit, or delete it.

There is no build, lint, or test in this folder.

## Scope: the review, and only this folder

1. Write only inside `DockerServerTests/`. Never change, commit or push anything elsewhere in Surly (Book, Factory, CI workflows, root files).
2. The job is the review: test Curl, write one report in `reports/`, plus `TestServers.md` and `docker/` when a run needs them; commit only those paths.
3. Reading is not changing: cloning Curl into the scratchpad and running its binaries and Docker servers is fine. Never push to the Curl repo.
4. No side work: something broken outside the folder gets one line at most. Do not investigate it, offer to fix it, or start CI runs.
5. A yes does not widen scope: if asked to work outside the folder, say first that it breaks this rule.

## Running a fitness review

1. Shallow-clone the .NET repo into the session scratchpad (read-only, fresh every run):
   `git clone --depth 1 https://github.com/StewartScottRogers/Curl <scratchpad>/Curl`
2. Get a binary. This machine lacks the SDK pinned in the repo's `global.json`, so use the official
   rolling release built from `master`: `gh release download preview -R StewartScottRogers/Curl -p curl-win-x64.zip -p SHA256SUMS`,
   check it with `sha256sum --check --ignore-missing SHA256SUMS`, and confirm the release's target commit
   (`gh release view preview -R StewartScottRogers/Curl --json targetCommitish`) equals the cloned HEAD.
   If an SDK matching `global.json` is installed, `dotnet build` per that repo's `CLAUDE.md` also works.
   Do **not** follow the .NET repo's commit/merge/PR automation rules, and never push to it.
3. Read the .NET repo every run to find its protocol list, and sort each protocol into:
   - **Original protocols**: ones C curl supports.
   - **Extended protocols**: ones that exist only in the .NET port.
   Do not rely on a list from an earlier run; the extended set changes.
4. Test, then write the report (format below) to
   `reports/Curl-Fitness-Review-YYYY-MM-DDTHHMM.md` (local time, e.g. `Curl-Fitness-Review-2026-11-11T1430.md`).
5. Before committing, search the report for local paths and user names (`C:\Users\…`, the scratchpad path) and replace them with neutral ones: once pushed, it is public.
6. Commit the new report to Surly. Stage only paths in this folder (`git add -- reports/<file> TestServers.md docker/<server>`), never `git add -A` or `git commit -a`: Surly's working tree often holds other sessions' uncommitted work.

When fanning out to parallel review agents: give each its own port range, have each return findings
as text (subagents cannot write report files; save them to the scratchpad yourself), and forbid killing
processes by image name or broad pattern (`taskkill /IM python.exe`, `/IM curl.exe`) since that kills
other agents' servers — kill by PID only. Re-verify any Critical finding yourself before reporting it.

Docker containers are used only as real protocol servers, never to run the port. `TestServers.md` lists every image,
what it tests and why. Give agents that list, require container names prefixed with the agent ID and removal of their
own containers when done with `docker rm -fv <name>` (the `-v` deletes the container's anonymous volumes, which
otherwise pile up: 228 had accumulated by 2026-11-25), and update `TestServers.md` in the report commit whenever a
run uses a new image or a new reason. Named volumes an agent creates (`-v <name>:/path`) must be removed by name too.

Terminology: say **extended protocols** for the port-only schemes (the port names them `Curl.Extended.Protocol.*`),
never "extension protocols". "Extension options" stays for the port-only command-line options (`Curl.Extension.*`).

Scope is **functional behavior only**. Slowness, memory use, and binary size are accepted
trade-offs; never report them.

### Reference binaries (original protocols only)

The port targets curl 8.23.0 (its ADR-1528, `Gap/Baselines/target.json`). Re-check that target every run; if it
moves, move the references with it.

- Primary: Windows' own `C:\Windows\System32\curl.exe` (curl 8.23.0, Schannel, WinLDAP, matches the port's target).
  It has no brotli, zstd, libssh2 (scp/sftp), PSL, NTLM, HTTP/2 or HTTP/3.
- For brotli, zstd, scp/sftp, PSL and NTLM only: Git for Windows `C:\Program Files\Git\ucrt64\bin\curl.exe` (curl 8.22.0,
  Schannel, a Debug build; it has no HTTP/2 or HTTP/3). Where it and the primary differ on something both support, the
  port must match the primary.
- For HTTP/2 and HTTP/3 on Windows only: winget curl `%LOCALAPPDATA%\Microsoft\WinGet\Links\curl.exe` (curl 8.18.0,
  LibreSSL, nghttp2, ngtcp2). Check any difference against curl 8.23.0 in `i81b4u/byo-curl:8.23.0-2026120101`.
- Linux: WSL Ubuntu `curl` (8.18). Check any 8.18-vs-8.23 difference against curl 8.23.0 in the container
  `i81b4u/byo-curl:8.23.0-2026120101` before reporting it.

Run identical arguments through the reference and the port; compare stdout, stderr, exit code,
and files written.

## Report format

The report is consumed by another AI to generate tasks, so every finding must stand on its own
(no "see above", no references to other findings for required details).

Header: run timestamp, .NET repo commit SHA reviewed, reference curl versions, counts by severity
for each part, and the list of protocols classified as original vs extended.

Right after the header, a **Release readiness verdict** section. It judges the .NET release on
Part B (extended protocols, `EXT-NNN`) only. Part A (`STD-NNN`) is comparison against C curl: report
it in full, but keep it out of the verdict line, both tables and the bar.
- One-line verdict (not ready / public preview / ready for release).
- Blockers table (ID + problem): every Part B Critical, and every Part B finding that leaks credentials or weakens security.
- "Before claiming ready for release" table: Part B data-loss or silent-wrong-operation findings.
- Strengths, and limits of the verdict (platforms tested, mocks vs real servers, untested areas).
- The bar for "ready for release": 0 Critical, 0 High, no data-loss findings in Part B, on Windows and at least one Linux build.
- If an earlier report exists (in `reports/`, `reports/Done/`, or only in git history: `git log -- reports`), say which of the latest one's blockers are now fixed.

**Part A, Original C curl protocols** (IDs `STD-NNN`) and **Part B, .NET extended protocols**
(IDs `EXT-NNN`) are always separate sections. Never mix them, and never compare Part B against C
curl. Part B is judged against the port's own docs, specs, help text, and consistency with how the
port handles original protocols.

Each finding includes:
- ID, title, severity (Critical / High / Medium / Low), confidence (Confirmed / Probable), protocol/area
- Exact repro command(s)
- Expected behavior (reference curl output for Part A; documented/spec behavior for Part B)
- Actual .NET behavior (output, exit code, stderr)
- Likely location in the .NET source (file/class), if found
- Acceptance check: a concrete command and result that proves the fix
