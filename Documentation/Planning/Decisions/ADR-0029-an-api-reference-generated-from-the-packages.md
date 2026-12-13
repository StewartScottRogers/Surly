<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0029: The website has an API reference, generated from the pinned packages

## Status

Accepted, 2026-12-13, at the author's request ("approve and publish"). Extends ADR-0014 and ADR-0027.

## Context

A fresh AI agent, given only the website's address, wrote a working C# program from two recipes. Its report named the biggest gap: the libraries' types could be learned only from examples, so a type or setting that no recipe shows could not be found. Ten public types of `Surly.Surl.Api` and `Surly.Curl.Api` were in no recipe.

The packages already carry what a reference needs: signatures in their assemblies, and a description of nearly every public member in the XML documentation file each ships.

## Decision

1. **`build/api_extract.py` writes `references/api.json`** from the three library packages at the versions in `packages.yml`: every public type and member, its C# signature, the value a new instance starts with, and its description. `build/extract-api.cs` reads the assemblies. Run it after every re-pin of a library.
2. **`references/api.json` is committed,** so the website build needs no .NET SDK. `lint.py` fails while its versions differ from `packages.yml`, so it cannot go stale.
3. **`build/api_reference.py` writes the pages:** for agents, one Markdown file per type under `api/<Package>/<Type>.md`, with indexes linked from `llms.txt` and `getting-started.md`; for people, one folded page per library.
4. **Links go both ways.** A type lists the recipes that use it; a C# recipe's page and Markdown name the types it uses and where they are described.
5. **Supporting types are included only when a public signature names them** (an exit code, a fault kind). The packages ship them without descriptions, and the pages say so.
6. **The programs' internal numbers** ("ADR-0101", "decision 7") are dropped from descriptions on the site. The programs' own documentation is not changed.

## Alternatives rejected

- **Write the reference by hand.** It would be wrong after the next release.
- **Extract during the website build.** Every publish would depend on nuget.org and a .NET SDK, to produce the same file each time.
- **Document every assembly in the packages.** There are over a hundred; a caller uses three.
