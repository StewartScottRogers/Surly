<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: plugin-protocol-teach-curl-a-new-scheme-from-an-agent

Verdict: accept with fixes

Checked against `Book/REVIEW.md` items 1 to 14, reading `recipe.yml`, `recipe.adoc`, `vault-agent.cs`, the two helper fixtures and `verified.yml` (status verified, all 11 cases pass on Windows, 2026-12-11, curl-mcp 0.4.0.0, surl-mcp 0.1.18), with the cited Curl ADR-1248 and ADR-1552 and the bibliography entries. I did not re-run `verify.py`; `verified.yml` is from today against the current pins.

1. Item 5, fixed. The Solution sentence said the `curl` tool "hands every `vault://` URL to `curl-proto-vault`", but the `no-cmd-metacharacters` case shows that on Windows a URL holding `&` is never handed to the `.cmd` helper. Changed to "hands `vault://` URLs to `curl-proto-vault`".
2. Item 14, fixed. The Windows `cmd.exe` paragraph was 68 words and two ideas (why `cmd.exe` is dangerous; what `curl` does about it). Split it in two after "could run the rest as another command."
3. Items 4 and 5, no change needed. The claims not run as cases are backed by citations: the full metacharacter list (`& | < > ^ " %`) and "a helper that must take such URLs on Windows has to be an `.exe`" are both stated in ADR-1248, which the paragraph cites; "headers, credentials and a proxy cannot reach the helper" rests on ADR-1552 and the `-u` and `-x` cases.
4. Item 8, no change needed. "The helper and the vault are the ones in the console recipe" is a pointer; the next sentences describe both, so the recipe reads alone.
5. Lint, not a recipe fault. `lint.py` reports `<<plugin-protocol-teach-curl-a-new-scheme-in-csharp>> points at no recipe or reference yet`. That twin is planned in `editorial/plan.yml` and the site marks it as to come; the pointer is correct once it is written.
6. Coverage note for the verifier, not a finding against the prose. `verified.yml` lists Windows only. The Discussion's statement that the program marks the sh script executable elsewhere is in the code but is untested until Linux and macOS runs exist.

All other items pass. Every option used (`-s`, `-S`, `-T -`, `-d`, `-u`, `-x`, `--noproxy "*"`, `CURL_EXTENSIONS=0`) is explained as it acts here. Each refusal gives its reason and the way around it. Acronyms are spelled out (URL, AI, MCP, SDK, HTTP, JSON). The voice is plain, with no "just", "simply" or exclamation marks. The last paragraph says when to use something else and links `surl-serve-your-own-protocol-in-process`. The case ids and claims are specific enough to port from.
