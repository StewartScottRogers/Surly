# Getting started: warn about the Windows curl install and say how to connect curl-mcp
key: warn-about-the-windows-curl-install
kind: factory
depends: []
status: done
## Why
On Windows, `dotnet tool install Surly.Curl` at 0.4.0-preview.22 installs a batch file, `curl.cmd`. cmd.exe parses its arguments again: the text after an `&` in a URL runs as a command, `%NAME%` is replaced by the environment variable, and `^` is dropped. Git Bash does not find `curl.cmd`, so `curl` there is still the system's curl, with no message. Filed as Curl BL-6739. `getting-started.md` recommends this install and says none of it.

The page also lists `curl-mcp` and `surl-mcp` with install commands only. An agent's host needs to know how to start them: the command, its arguments and the environment variables (`CURL_MCP_ROOT`, `CURL_MCP_SOCKETS`, `CURL_MCP_MAX_RESPONSE_BYTES`).

The page is written by `getting_started_markdown` in `Book/build/machine.py`.
## Acceptance
- [x] `getting-started.md` names the affected version (0.4.0-preview.22), the effect and the safe choices on Windows: the `curl.exe` of the GitHub release archive, or `curl-mcp`
- [x] The warning depends on the pinned version, so a re-pin to a release that fixes BL-6739 changes it to "versions before X"; it is not left stale
- [x] It says which `curl` Git Bash runs after the install, and how to check (`curl --version`)
- [x] It shows a host configuration that starts `curl-mcp`, tested by starting the host with exactly that command and listing its tools
- [x] `llms.txt` links the page with a description that mentions connecting an agent
- [x] `lint.py`, `verify.py` and `build.py` pass on the existing recipes
## Log
- 2026-12-13 planner (interactive, at the author's "file them"): written from an AI-agent usability audit of the published site.
- 2026-12-13 16:18 lane-1: started as mechanic
- 2026-12-13 lane-1 (mechanic): `getting_started_markdown` in `Book/build/machine.py` now writes a Windows warning and a "Connect an AI agent to curl-mcp" section; the `llms.txt` line for the page names both.
  - Reproduced with the pinned 0.4.0-preview.22 `curl.cmd` (tool-path install): from PowerShell `?a=1&whoami` ran `whoami`, `%T0543%` was replaced, `^` was dropped. Git Bash `type -a curl` did not list `curl.cmd`.
  - `curl --version` alone cannot tell this project's curl from Windows' `curl.exe` (same first line), so the page adds `curl --extended-help`.
  - Version gate: `CMD_SHIM_SEEN_IN` / `CMD_SHIM_FIXED_IN`. A re-pin past the seen version stops the site build until one of them is set. Both branches checked.
  - Host configuration tested: started with exactly the page's command (`dotnet dnx Surly.Curl.Mcp@0.4.0-preview.22 --yes`), tools/list gave parse_url, transfer, curl, build_url, version. The same shape for surl-mcp 0.1.18 also listed its tools.
  - Gates: `lint.py` 0 findings; `build.py` and `site.py` clean; `verify.py -j 4` on Windows: 1177 verified, 1 broken (`masque-run-http3-through-a-masque-proxy-from-an-agent`, case connect-ip, curl exit 56, QUIC datagram read aborted). Run alone right after, it verified. Not caused by this change (verify does not read the changed code); no fix task written.
  - Default taken: a page warning about a program fault stops the build on an unchecked re-pin (new row in `Policy/Defaults.md`).
- 2026-12-13 17:42 lane-1: failed: gate factory_scope: changed outside Factory/, Book/build/, Book/templates/, Documentation/Planning/Decisions/: Book/parts/01-foundations/chapters/01-serving-files/recipes/http-choose-the-http-version/verified.yml, Book/parts/01-foundations/chapters/01-serving-files/recipes/http-fetch-a-file-with-an-awkward-name-from-an-agent/verified.yml, Book/parts/01-foundations/chapters/01-serving-files/recipes/http-fetch-a-file-with-an-awkward-name-in-csharp/verified.yml, Book/parts/01-foundations/chapters/01-serving-files/recipes/http-fetch-a-file-with-an-awkward-name/verified.yml, Book/parts/01-foundations/chapters/01-serving-files/recipes/http-follow-links-inside-the-served-folder/verified.yml, Book/parts/01-foundations/chapters/01-serving-files/recipes/http-hide-and-show-dot-files/verified.yml, Book/parts/01-foundations/chapters/01-serving-files/recipes/http-serve-a-directory/verified.yml, Book/parts/01-foundations/chapters/01-serving-files/recipes/http-serve-a-small-website-from-an-agent/verified.yml, Book/parts/01-foundations/chapters/01-serving-files/recipes/http-serve-a-small-website-in-csharp/verified.yml, Book/parts/01-foundations/chapters/01-serving-files/recipes/http-serve-a-small-website/verified.yml
- 2026-12-13 17:42 lane-2: started as mechanic
- 2026-12-13 17:48 lane-2 (mechanic): lane-1 failed only factory_scope: its whole-book `verify.py` wrote the untracked `verified.yml` files. Its change to `machine.py` is kept as it is. Run again here: `lint.py` 0 findings; `build.py` (1178 recipes) and `site.py` clean; `site.py` rewrote three tracked files in `Book/dist/` (pitch.*), restored, so the tree is as before the run. The page's `curl-mcp` configuration started again and listed parse_url, transfer, curl, build_url, version. `verify.py` not run again (it does not read the changed code); lane-1's result stands. A later check should use `verify.py --no-write`. Default taken: stop the build on an unchecked re-pin (decision-pending, now in the inbox).
- 2026-12-13 17:53 lane-2: gates passed; done
