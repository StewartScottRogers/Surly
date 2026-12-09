<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: scp-copy-a-file-both-ways-from-an-agent

Verdict: accept

Checked against Book/REVIEW.md (items 1 to 12), reading recipe.yml, recipe.adoc, program.cs and verified.yml (status verified, all five cases pass, windows, 2026-12-09). I did not re-run verify.py; the verified.yml is from today with the pinned versions. No fixes made, no cases added or changed.

1. Fitness (1 to 3): met. The Problem is an agent sending one file to an `scp://` server and getting it back with the host key pinned; the Solution does exactly that, plus a store check. No option is there only to pass the test: `-s`, `-S`, `-u`, `-T`, `--hostpubsha256`, `--hostkey`, `--user`, `--allow-uploads` are all used and all explained.
2. Truth (4, 5): every Discussion claim maps to a case: upload and 11-byte store (solution), same bytes back (round-trip), exit 60 (wrong-pin), exit 25 with a working download (uploads-off), exit 67 (wrong-password). Minor, not blocking: "refuse the server before logging in" is stated in the wrong-pin claim, but the test sends the correct password, so it shows the pin refusal, not the order. The cases are not mine to change; the author may soften the wording in both places.
3. Truth (7): the uploads refusal names `--allow-uploads` as the loosening option and says it is off by default. It does not say why off is the default; a reason would need a citation or case, so I did not add one. Optional improvement.
4. Reader (8, 9): readable alone. SCP, MCP, SDK, JSON, SSH and SHA-256 are spelled out on first use. `SURL_MCP_ROOT` and `CURL_MCP_ROOT` appear in the prose without a case that proves the confinement; the program sets them but nothing tests that they confine. Minor; consider dropping "each confined" or leaving it as a description of what the program sets.
5. Reader (10): voice is plain and dry; no exclamation marks, "simply" or "just".
6. Machine (11, 12): the Problem sentence and `mcp-tools`, options and `exit-codes` lists are enough to select this recipe from the index. Case ids and claims state the exit codes and outputs a port could implement against.
7. Coverage note: verified on windows only; the other platforms are for the next re-pin.
