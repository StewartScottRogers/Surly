<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0030: One count of verified recipes, the output that was seen, and protocols counted apart from features

## Status

Taken, 2026-12-13, on an outside review of the website that the author passed on. Not yet confirmed by the author item by item. Amends ADR-0016 item 3 and reverses the second rejected alternative of ADR-0028.

## Context

The review compared the site with itself and found three places where it claimed more than it showed:

- The front page and `llms.txt` said 1,174 of 1,174 recipes were verified. The Verification page said 1,172. Both followed their rule: the first counted a recipe that passed on a retry, the second did not (ADR-0028 kept both on purpose). To a reader it is a contradiction.
- The front page promises the observed result beside each claim. Of 8,992 cases, 2,676 check their output with a pattern, and for those the book printed the pattern. `verify.py` threw the output away.
- The front page said 113 protocols. That counted the names in the recipes' `protocols:` lists, where `http` and `https` are two and "download checksums" is one. `references/protocols.yml` has 84 entries: 40 protocols and 44 curl features with no URL scheme (ADR-0023).

## Decision

1. **`verified` means every claim passed the first time on Linux, macOS and Windows.** A recipe with no failure that needed a retry, or that a platform has not run, is `partial`, with the reasons under `verified.partial`. `verify_results.py` sets it, so the front page, `llms.txt`, the index, the badges and the Verification page all count the same field. `recordVersion` becomes 1.1.
2. **`verify.py` keeps what a pattern case printed,** under `observed` in `verified.yml`, up to 1,500 characters, with the run's ports and temporary folder written as the book writes them. The claims table and the Solution show it ("printed"), from Linux when there is a choice. A case with an exact expected output needs none. With no recorded output, the table says that the result is a pattern.
3. **Protocols and curl features are counted and headed apart** on the front page, the contents, the appendix and in `llms.txt`. They stay in one numbered list, so no number or anchor changes.
4. **The README's count is read from the site** (`badge-verified.json`), not typed in.

## Alternatives rejected

- **Count a retry as verified everywhere.** One number, but it hides the flaky recipes that the Verification page exists to show.
- **Replace the patterns with exact outputs.** Dates, ports and identifiers differ on each run; that is why those cases use a pattern.
- **Show the pattern beside the output.** It is in `recipe.yml` and the JSON for anyone who wants to test with it; in the table it crowded out the result.

## Consequences

- The observed output appears only for recipes verified by a run made after this change, so it needs one new run on a `verify-run/` branch with the same pins.
- Output that varies will differ from a reader's. A note under each table that has any says so.
- A recipe that is flaky in the newest run lowers the headline until it is fixed or a later run passes it cleanly.
