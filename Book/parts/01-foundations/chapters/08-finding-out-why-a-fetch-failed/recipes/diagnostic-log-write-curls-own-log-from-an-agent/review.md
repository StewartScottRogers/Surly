<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: diagnostic-log-write-curls-own-log-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, reading `recipe.yml`, `recipe.adoc`, `diagnostic-log.cs` and `verified.yml` (status `verified`, 2026-12-11, Windows, curl-mcp 0.4.0.0, surl-mcp 0.1.18, ModelContextProtocol.Core 2.4.0; all nine cases pass). `verify.py` was not re-run: the prose fixes below touch no case or program. `lint.py` passes for this recipe after the fixes, apart from the expected "to come" link noted in finding 6.

1. **Item 14, fixed.** Four Discussion paragraphs ran past 60 words (65, 69, 70 and 84). Split each at its own idea break: the `curl` tool's answer from what `-f`, `-sS` and `-o` do; resolving `--log-file` from the `PathRefused` refusal; what the log is from what the Solution's log says; the line format from what the program keeps. The `--log-level` paragraph was also split so `verbose` has its own. Every paragraph is now 59 words or fewer. No sentence's meaning changed; "what follows that ... from one operating system to another" was shortened to "The rest ... between operating systems".
2. **Item 4, fixed.** "`stop_server` takes the `server_id`, stops the server and frees its port" claimed that the port is freed, and no case checks that. Changed to "takes the `server_id` and stops the server". The refused connection in `warning-level`, `error-level` and `to-standard-error` does prove the server stopped.
3. **Item 9, fixed.** `hsts` is an acronym the reader may not know. It is now spelled out on first use: "`hsts` (Hypertext Transfer Protocol Strict Transport Security)".
4. **Item 7, fixed.** The `PathRefused` paragraph said what was refused but not that confinement is the default or what would loosen it. Added "Confinement is the default; to log elsewhere, give `curl-mcp` a `CURL_MCP_ROOT` that holds that place." This restates the confinement the paragraph before already describes, so it needs no new case. The `404` needs no such sentence because the file is not there.
5. **Item 4/5, left as is.** "`-v` shows what went over the wire" and the mapping of log parts to steps (reading the command line, starting the transfer, and so on) have no case in this recipe and rest on the `<<curl-readme>>` citation. That is acceptable under item 5. A case that runs `-v` beside `--log-file` and shows that the two outputs differ would make it firmer, but it is not required.
6. **Item 8, note.** See Also points at `<<diagnostic-log-write-curls-own-log-in-csharp>>`, which does not exist yet. Lint reports it as "points at no recipe or reference yet", and `site.py` shows such a link as to come. It is a pointer, not a prerequisite, so the recipe still reads alone.
7. **Item 3, nit, left as is.** In the Solution, `-o report.txt` writes nothing, because `-f` stops the `404` body. It keeps any body out of `standardOutput`, and the Discussion says so ("sends any body to a file"), so it is not there only for the test.

Items 1, 2, 6, 10, 11, 12 and 13 pass. The Problem is the reader's and names the agent, the exit code and the log. Every option in `curl-options` is explained for what it does here. The voice is plain, with no "simply", "just" or exclamation marks. The case ids and claims are specific enough to port from, including the exact log levels and parts and the `PathRefused` text. The Discussion names `-v` and the exit-code recipe for nearby problems.

No case was added or changed.
