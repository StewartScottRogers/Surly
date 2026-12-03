# Decisions

Architecture decision records for the Surly monorepo. One file per decision, numbered `ADR-0001-...md` onward, in the same form the Curl and Surl repositories use.

## Recorded

- [ADR-0001](ADR-0001-licensing-per-folder.md) - Licensing is decided per folder; the book and its code are all rights reserved.
- [ADR-0002](ADR-0002-the-imprint-is-oh-really-media.md) - The imprint is "Oh Really Media", and the book's identity lives in one file.
- [ADR-0003](ADR-0003-attribution-first-rights-and-the-licence-split.md) - Attribution first; prose under Creative Commons Attribution-NoDerivatives, example code under Apache 2.0. Checklist in `Book/RIGHTS.md`.
- [ADR-0004](ADR-0004-asciidoc-source-and-a-structure-that-grows.md) - One AsciiDoc source, recipes keyed not numbered, ordered by difficulty, indexed for machines.
- [ADR-0005](ADR-0005-the-recipe-is-an-executable-specification.md) - A recipe is an executable specification; the prose is a view of it. Lint, verify, review gates.
- [ADR-0006](ADR-0006-a-dark-factory-for-the-book-that-never-blocks.md) - A dark factory for the book that never blocks, feeds the program boards, and is built as policy on a runtime-neutral harness. Lives in `Factory/`.
- [ADR-0007](ADR-0007-the-cover-the-mark-and-the-landing-page.md) - An original Gila monster mark, a cover of our own design, and a landing page on GitHub Pages that is the book's home; pitch in `Book/dist/`.
- [ADR-0008](ADR-0008-recipes-from-code-and-agents.md) - Recipe schema 2: C# file-based-app cases (`Surl.Api`, `Curl.Api`, `Libcurl`) and MCP tool-call cases (`surl-mcp`, `curl-mcp`), in their own chapters inside the difficulty tiers.

- [ADR-0009](ADR-0009-a-thousand-recipes.md) - About 1,000 recipes, a third each on the console, C# and agents; triplets where they fit; Part 6 Scenarios; the plan approved first; batches of about 60.
- [ADR-0010](ADR-0010-the-book-follows-the-nuget-packages.md) - The book follows the nuget.org packages, not the repositories: exact versions in packages.yml, verify restores from nuget.org, agent recipes start hosts with dnx, console recipes keep release binaries until the programs are .NET tools.
- [ADR-0011](ADR-0011-program-tasks-from-a-judgment-file.md) - A verifier lane's judgment goes in `Factory/Faults.yml`; `verify.py --program-tasks` files each task with the target board's own script and points at it from `verified.yml`.
- [ADR-0012](ADR-0012-program-task-pointers-are-committed.md) - Program-task pointers live in the committed `Factory/Program-Tasks.yml`, not in `verified.yml`, which is never committed; supersedes ADR-0011 item 4.
- [ADR-0013](ADR-0013-the-factory-uses-at-most-64-gb.md) - Everything the factory runs at once uses at most 64 GB of memory; each lane gets an equal share; the rule is in `Factory/Policy/Lanes.md`.

## Open

The book's method is settled (ADR-0004, ADR-0005, ADR-0008, `Book/AI.md`), and the chapter list is accepted (`Book/editorial/chapter-list.md`). Still to decide:

- Migration method for the two solutions (subtree with history, or otherwise) and when.
- Shared build properties and quality gates at the root versus per solution.
- Release and versioning of the two programs from one repository.
- When the Curl and Surl boards migrate onto `Factory/` (with the programs' migration).
