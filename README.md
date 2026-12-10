# Surly

<a href="https://stewartscottrogers.github.io/Surly/"><img src="https://stewartscottrogers.github.io/Surly/cover.png" alt="The cover of Surly: The Surl and Curl Cookbook" width="240"></a>

**Read the book online: [stewartscottrogers.github.io/Surly](https://stewartscottrogers.github.io/Surly/)**, every recipe with its checked claims, searchable, free.

Published by [Oh Really Media](https://www.ohreallymedia.com/books/surly.html), coding cookbooks for people and AI agents.

Surly is the monorepo for two matched programs and the book that describes them:

- **Curl** - a drop-in replacement for the curl command-line tool, in C# on .NET 10. Today at [StewartScottRogers/Curl](https://github.com/StewartScottRogers/Curl).
- **Surl** ("Server URL") - the server-side mate of curl: for every request curl can make, Surl is the server that answers it. Today at [StewartScottRogers/Surl](https://github.com/StewartScottRogers/Surl).
- **The packages** - everything the book's recipes install, on nuget.org: [Surly packages](https://www.nuget.org/packages?q=Surly.&includeComputedFrameworks=true&prerel=true) (`surl` and `curl` as the .NET tools `Surly.Surl.Console` and `Surly.Curl`, the C# libraries, the two MCP hosts).
- **Surly** - a cookbook, in the Problem / Solution / Discussion form, in which every recipe pairs a `surl` command that listens with a `curl` command that talks to it.

## Layout

| Folder | Holds |
|---|---|
| `Curl/` | The Curl solution, once migrated here with its history |
| `DockerServerTests/` | Outside fitness reviews of the Curl port against C curl, migrated here with their history (ADR-0015) |
| `Surl/` | The Surl solution, once migrated here with its history |
| `Book/` | The Surly cookbook |
| `Factory/` | The unattended production line that writes and maintains the book |
| `Documentation/Planning/Decisions/` | Architecture decision records for the monorepo itself |

`Surly.slnx` at the root will reference both solutions' projects once they are migrated.

## Licensing

Curl and Surl are open source under their own licences. The book is copyright © 2026 Stewart Rogers: its prose under Creative Commons Attribution-NoDerivatives 4.0, its example code under Apache 2.0. See `LICENSE.md`.

## Status

- **The book is written and published.** 1,000 recipes in six parts, each with its claims run as tests on Windows, Linux and macOS. The live count is on the [website](https://stewartscottrogers.github.io/Surly/), built from this repository's `master` by `.github/workflows/book.yml`.
- **The book's source is here, in `Book/`.** The website, its Markdown and JSON copies, and its counts are generated from it. Every page names the source commit it was built from.
- **Curl and Surl are not here yet.** `Curl/` and `Surl/` are placeholders until the two solutions are migrated with their history. Until then their source and releases are in their own repositories, linked above. The book verifies against the releases pinned in `Book/build/pins.yml` (commits) and `Book/build/packages.yml` (nuget.org versions), not against these folders.
- **For AI agents:** start at [llms.txt](https://stewartscottrogers.github.io/Surly/llms.txt). Every recipe is also data at `recipes/<key>.json`, described by [the recipe schema](https://stewartscottrogers.github.io/Surly/schema/recipe.schema.json).

Decisions and their reasons are in `Documentation/Planning/Decisions/README.md`.
