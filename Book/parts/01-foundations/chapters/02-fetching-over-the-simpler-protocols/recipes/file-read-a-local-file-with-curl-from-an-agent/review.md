<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: file-read-a-local-file-with-curl-from-an-agent
Verdict: accept with fixes

Checked against Book/REVIEW.md (all twelve points), Book/AI.md, recipe.yml, recipe.adoc, read-file.cs, the generated claims block and verified.yml (verified 2026-12-09, Windows only, all five cases pass). I did not re-run verify.py.

1. Fixed (item 9): "JSON" was not spelled out. It now reads "JavaScript Object Notation (JSON)".
2. Fixed (item 4): the Discussion said Windows starts a host through `cmd.exe`, which mangles a path with a space. No case shows it. Removed the reason; the environment variable stays.
3. Fixed (items 4, 5): "the console `curl` refuses it with exit 3" and "reads `data` as a host name" have no case here (the first belongs to another recipe), and "finds a path outside `CURL_MCP_ROOT`" described a mechanism no case proves. The paragraph now says only what the `relative-refused` case shows: refused before `curl` runs, `PathRefused`, no exit code.
4. Fixed (item 5): "that is the form `curl` reads on every platform" was verified on Windows only. It now says "read in these cases".
5. Fixed (item 5): removed "so an agent cannot read what its root does not hold", a generalisation beyond the `outside-the-root` case.
6. Open, minor (item 7): the Discussion explains that the refusals exist but not why confinement is the default or which setting loosens it. `CURL_MCP_ROOT` is the obvious candidate. Needs a case that widens the root before the Discussion can say so; I did not add one.
7. Open, minor (item 4): the `-s` sentence (progress meter and error message kept out of the answer) has no case; it restates documented `curl` behaviour. Acceptable, but a case with `-s` removed would settle it.
8. Open (verification): only Windows is recorded in verified.yml; the book's CI runs three platforms, so the next verify should fill in the others.

Fitness, reader and machine points (1 to 3, 8, 10 to 12) pass: the Problem is the reader's and matches the Solution, the recipe reads alone, the voice is plain with no exclamation marks, "simply" or "just", and the case ids and claims are specific enough to port. No cases were changed or added.
