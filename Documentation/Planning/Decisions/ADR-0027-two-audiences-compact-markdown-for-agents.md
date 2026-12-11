<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0027: Two audiences: a recipe's Markdown is compact data for agents, its web page is prose for people

## Status

Accepted, 2026-12-10, at the author's request (apply the dual-audience cookbook standard to the book). Amends ADR-0014 item 3. Adds `REVIEW.md` items 13 and 14.

## Context

The book has two readers: a person who wants to know when and why a recipe applies, and an AI agent that wants the commands, the expected results and the limits with nothing else. ADR-0014 and ADR-0020 already gave the agent `llms.txt`, `recipes/<key>.json` and `index.jsonl`. But `recipes/<key>.md` was converted from the rendered HTML page, so it carried the full Problem, Solution and Discussion prose, and then repeated the Discussion's claims in its checked-claims list. It was the people's page in another format, not a page for agents.

The people's page had two gaps of its own. Nothing asked a recipe to say when it is the wrong choice, and nothing kept Discussion paragraphs short.

## Decision

1. **`recipes/<key>.md` is compact, and it is generated from `recipe.yml`**, not from the rendered page. `machine.py` writes, in this order:
   - the title, then `key: value` facts: key; status with the versions, platforms and date of the last verify; surface; protocols; the Problem; options; exit codes; API types; MCP tools; side effects (from `agent.py`); the port convention; and the addresses of the chapter list, the prose page, the JSON and `recipe.yml`
   - fixtures, setup lines, servers and seed lines, with each command shown as the book shows it (port 8080 upward)
   - every case on one line, `id [verify result]: command -> exit N; stdout "..."`, followed by its claim, with any output too long for that line in a block below it
   - each C# program in full, then the related recipes and the cited references (from the rendered page, where the build resolves the citation keys)
2. **No prose in it but the Problem.** The Discussion stays on the HTML page. The cases already state every claim it makes (`AI.md`: "A claim you cannot write a case for does not go in the Discussion"), so the agent loses no fact.
3. **The acronym rule is for prose.** The generated files for agents write names the way the commands do. `AI.md` says so.
4. **Every recipe says when not to use it, in short paragraphs.** `AI.md` step 4 and the three templates now ask for both. `REVIEW.md` checks them as items 13 and 14, added at the end so the numbers that earlier reviews cite still hold.

## Alternatives rejected

- **Drop the Markdown and point agents at the JSON alone.** The JSON is meant to be run, not read. It is about 2.6 times the size of the compact Markdown, and every page already links to the Markdown (ADR-0014 item 6).
- **Shorten the converted prose.** Any cut made by rule would remove facts unevenly. Generating from `recipe.yml` keeps every claim and only drops the explanation.
- **Hand-written agent blocks in `recipe.adoc`.** They would drift from `recipe.yml`, which is the recipe (ADR-0005).

## Consequences

- `http-serve-a-directory.md` goes from 4,534 to 2,634 bytes. C# and MCP recipes keep their program in full, because the program is the solution.
- An agent that wants the reasoning follows the `prose:` address to the HTML page.
- Existing recipes meet items 13 and 14 as they are reviewed again. They are not rewritten in bulk.
