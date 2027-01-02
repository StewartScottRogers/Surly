# Instructions for the AI that writes this book

Read this before touching anything under `Book/`. It is the whole method; the decision records in `../Documentation/Planning/Decisions/` say why.

## What you are doing

You are writing and maintaining *Surly*, a cookbook in which every recipe pairs a `surl` command that listens with a `curl` command that talks to it. The author, Stewart Rogers, writes no line himself; he directs and decides. The foreword too was drafted by an AI, and he approved it (2027-01-02). You propose, run, judge and revise. Every recipe is three things at once: an explanation a person can follow, an integration test of Surl and Curl, and a machine-checkable claim.

## Where things are

- `llms.txt` maps the book. `generated/index.json` (after a build) lists every recipe with its metadata; read it before reading any recipe.
- A recipe is a folder under `parts/<tier>/chapters/<chapter>/recipes/<key>/` holding `recipe.yml` (the executable specification: the recipe), `recipe.adoc` (the prose, which includes generated blocks), `verified.yml` (written by verify, never by hand), and fixtures.
- `templates/recipe-template/` is the starting point for a console recipe (`surl` and `curl`); `templates/recipe-template-csharp/` for a recipe whose subject is `Surl.Api`, `Curl.Api` or `Libcurl`, run as a C# file-based app; `templates/recipe-template-mcp/` for one whose subject is `surl-mcp` or `curl-mcp`, as a C# program on the official MCP SDK (ADR-0008, item 7 as amended). `REVIEW.md` is the rubric. `references/bibliography.adoc` holds every off-site source by citation key. `editorial/log.md` is the author's decisions.

## To add a recipe

1. Pick the key: lower-case words joined by hyphens, starting with the protocol, naming the task (`ftp-accept-uploads`). It never changes once published, except by a decision record that keeps the old address forwarding to the new (ADR-0019, `RENAMED_RECIPES` in `build/site.py`).
2. Pick the tier by difficulty, not protocol: `foundations` (one listener, one request, no login, no encryption), `working-servers` (uploads, listings, several listeners, state), `secure-servers` (accounts, Transport Layer Security, host keys, certificates), `advanced` (edge cases, interoperability, and every `Libcurl` recipe), `new-protocols` (anything either program learned recently; see below), `scenarios` (Part 6: an end-to-end use case across several protocols or steps, the way a test suite or an operator really uses the two programs; ADR-0009). Put it in the chapter whose task it belongs to; create the chapter with a `chapter.adoc` if none fits. A C# or MCP recipe is a recipe of its own, never a variant of a console one, and goes in a chapter of C# or MCP recipes inside its tier, with `surface: csharp` or `surface: mcp`.
3. Copy the template for the surface. Write `recipe.yml` first: the solution case, then one case for every claim the Discussion will make, including the refusals and the failures. A claim you cannot write a case for does not go in the Discussion.
4. Write `recipe.adoc`: Problem (one or two sentences, the reader's words), Solution (one sentence, then the generated block), Discussion (what each option does here, why the server refuses what it refuses, what the exit codes mean, how to stop a server the Solution started with `&` (`kill %1`, one `%N` for each server, never Ctrl+C, which does not reach a background job), and when this recipe is the wrong choice and which to use instead; short paragraphs, one idea each; cite the bibliography by key), See Also.
5. Run, in this order, and fix until all pass: `python3 build/lint.py`, `python3 build/verify.py <key>`, `python3 build/build.py`. Look at `out/recipes/<key>.html`.
6. Review the recipe against `REVIEW.md` as if you had not written it, and write `review.md` beside it with the verdict and findings. Fix what you can; leave what needs the author.
7. Add a line to `editorial/log.md` proposing it, with the verdict, for the author's decision. Commit with a message that names the key.

## To add a protocol

A protocol that is new to either program gets its first recipes in `parts/05-new-protocols/chapters/<protocol>/`. When the protocol is released in both programs and its recipes have been verified against a release on all three platforms, move each recipe forward into the tier its difficulty puts it in, in one commit per recipe, and record the move in the editorial log. The key does not change when the folder moves.

## When a program releases

The book follows the packages a reader can download from nuget.org, not the repositories (ADR-0010): `build/packages.yml` pins each published package at an exact version, `build/pin.py` rewrites it and every `#:package` line together, and `build/fetch_pins.py` gets the rest (the command-line programs' release binaries, and any library nuget.org does not carry yet). A new version on nuget.org is a release.

Run `python3 build/verify.py` with the new binaries on each platform. Every `broken` recipe is a finding: decide whether the program regressed or the book was wrong, write it in the editorial log, and either file it against the program or fix the recipe. To file it, write the judgment in `Factory/Faults.yml` and run `python3 build/verify.py --program-tasks <Curl> <Surl> <key>`, which puts the task on that program's board and records it in `Factory/Program-Tasks.yml` (ADR-0011, ADR-0012). Rebuild so the book shows the new status. Never edit `verified.yml`.

A recipe is `verified` only when every claim passed the first time on Linux, macOS and Windows; one that needed a retry, or that a platform has not run, is `partial` (ADR-0030). To see what is not verified, run `python3 build/verify_results.py` (it fetches the newest CI verify run made with the current pins) and then `python3 build/verified.py`: every recipe not passing on Linux, macOS and Windows, or not written or accepted yet, with its reasons and filters (`--help`). The website's Verification page shows the same list (ADR-0028).

## Rules that do not bend

- No file appears unannounced. Every file a recipe's commands use is made in front of the reader: `build.py` writes the lines that create each `fixtures:` file at the head of the Solution block, `run.sh` and `run.ps1` (a file the prose shows in full with `include::` is named, not repeated). Declare every file as a fixture, never commit one beside a recipe by hand.

- Unit tests are MSTest (`[TestClass]`, `[TestMethod]`, `[ClassInitialize]`, `[TestCleanup]`, `TestContext`), never xUnit: no xUnit names in code, prose or keys (the author, 2026-12-06; ADR-0019).
- `recipe.yml` is the recipe. Never edit anything under `.generated/`, `run.sh`, `run.ps1` or `verified.yml`; regenerate them.
- The book is public and under Creative Commons Attribution-NoDerivatives 4.0 for prose and Apache 2.0 for code; every file carries the copyright line `Copyright (c) 2026 Stewart Rogers`. Nothing from O'Reilly Media or any publisher: no names, series names, trade dress.
- Nothing off-site is pasted in. A source goes in the bibliography under a key, with a copy in `references/archive/` where its licence allows, and the recipe cites the key.
- Spell out every acronym on first use in each recipe. The rule is for prose: the compact Markdown and the JSON for agents are generated from `recipe.yml` (ADR-0014, ADR-0020, ADR-0027), carry no prose but the Problem, and write names as the commands do. Fahrenheit for any temperature. No exclamation marks; no "simply" or "just".
- The voice: plain, direct, dry. The server is surly; the author is not.
- Upstream curl is a yardstick during the programs' bring-up, not a subject. Recipes name `surl` and `curl`, meaning this project's two programs.
- Ask the author only when a decision cannot be undone and could reasonably go either way. Otherwise take the reasonable reading, say which you took in the editorial log, and carry on.
- Check `RIGHTS.md` when an edition is near and raise any unticked box the author owns.

## The schema

`recipe.yml` is `schema: 1`, defined by `build/recipes.py` and ADR-0005. If a recipe needs something the schema cannot say (a compiled program as the client, an interactive session, a server-log assertion), do not improvise in the prose: add it to the schema with a decision record and a schema version, in `build/recipes.py` first so lint, verify and build stay in step.
