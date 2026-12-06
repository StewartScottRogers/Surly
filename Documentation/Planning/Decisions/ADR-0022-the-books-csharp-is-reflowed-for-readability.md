<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0022: The book's C# is rewritten for readability, behaviour unchanged

## Status

Accepted, 2026-12-06, by the author ("can we reflow all 1000 code sample usinig the new skill"; after the scope was set out, "approve").

## Context

The author made the user-level skill `human-readable-csharp`, which asks for C# that reads like clear prose. It wants domain names, booleans phrased as questions, and `var` only where the type is visible. It wants guard clauses first, nesting no deeper than two levels, pattern matching and LINQ where they read better, no nested ternaries, and comments only for why. 666 of the 1,000 recipes have C# programs: 333 C# recipes and 333 agent (MCP) recipes, in 58 chapters, about 73,000 lines. The other 334 recipes are shell commands only.

## Decision

1. Every C# program in the book is rewritten under the skill. Each program must still do and print exactly what it did, so every case still passes. `recipe.yml`, the `#:package`, `#:sdk` and `#:project` lines, the Surl and Curl API names, MSTest, the arguments and the file names do not change. `recipe.adoc` changes only where it names something the program now calls differently.
2. The factory does it in 58 tasks of a new kind, `reflow`, one per chapter, each listing its recipes in `recipes: [...]`. The gates run lint, verify and build over every listed recipe. Unlike a revision, verify must report every recipe `verified`. One fresh reviewer run reads the skill and the diff, may make small fixes, and writes `Factory/Reviews/<task key>.md`, whose verdict must be accept (`Factory/Policy/Gates.md`).
3. A recipe whose program changed shows as a draft on the website until the next CI verify run. The operator runs CI on all three platforms after each shift.

## Consequences

- Programs may grow by 10 to 20 percent: explicit types and named helpers take lines.
- New C# follows the skill from the start (the author's standing rule).
