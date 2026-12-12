<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: plugin-protocol-teach-curl-a-new-scheme-from-an-agent

Verdict: accept

Checked against `Book/REVIEW.md` items 1 to 14, reading `recipe.yml`, `recipe.adoc` and `verified.yml` (status verified, all 11 cases pass on Windows, 2026-12-11, curl-mcp 0.4.0.0, surl-mcp 0.1.18). `lint.py` reports nothing for this recipe. I did not re-run `verify.py`; `verified.yml` is from today against the current pins. I made no changes.

1. Items 1 to 3, pass. The Problem is the reader's (an in-house scheme, a helper already written, an agent to fetch and upload); the Solution is the one `vault-agent.cs` run, with the helper's folder on `curl-mcp`'s `PATH` as the only addition.
2. Items 4, 5 and 7, pass. Each Discussion claim maps to a case: fetch (`solution`), `transfer` (`transfer-tool`), `-T -` and `-d` uploads, helper error (exit 56), missing helper (exit 1), `CURL_EXTENSIONS=0`, `-u` (exit 4), `-x` (exit 97) with `--noproxy` as the way round, and the Windows `cmd.exe` refusal (exit 7). The metacharacter list and the "needs an `.exe`" advice rest on the cited ADR-1248. Every refusal says why and names its loosening option where there is one.
3. Nit, no change needed (items 4 and 6). Three sentences state things with no case of their own: `-s` and `-S` keep the progress meter out and the errors in; a file with no extension is not a program on Windows; the program marks the script executable elsewhere. The first two are what the cases' exact `standardError` text and the `.cmd` shim already depend on. The third is untested until Linux and macOS runs exist, because `verified.yml` lists Windows only. This is for the verifier, not the prose.
4. Item 6, pass. Every option and environment variable used is explained as it acts here.
5. Items 8 and 9, pass. "The helper and the vault are the ones in the console recipe" is a pointer, and the next paragraph describes both. Acronyms are spelled out on first use.
6. Item 10, pass. No exclamation marks, "simply" or "just".
7. Items 11 and 12, pass. The Problem names the scheme, the agent and both directions. Case ids and claims give exact exit codes, failure kinds and output lines, enough to port.
8. Item 13, pass. The last Discussion paragraph says when this is the wrong recipe (the agent needs headers, credentials or a proxy) and links the in-process alternative.
9. Item 14, pass. No Discussion paragraph is over 60 words.
