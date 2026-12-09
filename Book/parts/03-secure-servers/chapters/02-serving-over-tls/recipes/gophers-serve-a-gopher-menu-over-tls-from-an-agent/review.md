<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: gophers-serve-a-gopher-menu-over-tls-from-an-agent

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), Book/AI.md, recipe.yml, recipe.adoc, program.cs and verified.yml (verified 2026-12-09, windows, all four cases pass; not re-run).

1. Fixed (item 9): "JSON" was used without being spelled out. Now "JavaScript Object Notation (JSON)" on first use.
2. Fixed (items 5, 12): the Discussion said a test of a certificate "never sets" `insecure`; "never" had no case. It now says "must not set it", matching the claim of the `skip-verification` case.
3. Fitness (1 to 3): the Solution does what the Problem states, with only the options the cases need (`--cert`, `--key`, `--list-directories`, `files`, `caFile`). Nothing is there only to pass the test.
4. Truth (4 to 7): each Discussion claim traces to a case: `solution` (menu line and `PORT` substitution), `untrusted` (no `caFile`), `wrong-name` (`localhost` versus `127.0.0.1`), `skip-verification` (`insecure`). Every option used is explained as it acts here. Both refusals say why, and the one loosening option, `insecure`, is named.
5. Reader and machine (8 to 12): readable alone; the other acronyms are spelled out, the voice is dry, with no exclamation marks, "simply" or "just". Case ids and claims are specific enough for a port.

No cases were changed or added.
