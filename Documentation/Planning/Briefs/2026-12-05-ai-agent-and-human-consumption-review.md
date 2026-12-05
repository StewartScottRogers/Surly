<!-- Copyright (c) 2026 Stewart Rogers. -->
# Review of the AI agent and human consumption brief

The review that [the brief](2026-12-05-ai-agent-and-human-consumption.md) asks for, written on 2026-12-05 against the repository at `20f906bd` and the site as published that day. Nothing in it is implemented yet. Each change waits for the author's accept, as the brief says.

## The short answer

Surly already has most of what the brief asks for, because ADR-0005 made `recipe.yml` the single source of truth. Every claim is a case, `verify.py` runs it against a real `surl` and `curl` and records the evidence, and the human page, the Markdown, the index and `run.sh` are all generated from that one specification. The brief's source-of-truth rule is already the project's rule.

The one serious gap is **Proposal 13, conflicting status**. The site says every recipe is a draft and that every claim is "not recorded". In fact CI verifies all 1,000 recipes on Windows, Linux and macOS, and the programs are released on nuget.org. The verify results never reach the site's build. An agent reading the site today is told not to trust claims that have passed. Fixing that comes first.

Most of the rest are small generated additions. Four proposals should be rejected, because they would add a second taxonomy, a second entry point, or claims the build cannot prove.

## 1. Current state and decision matrix

| # | Proposal | State | Decision | What exists, and the gap |
|---|---|---|---|---|
| 1 | A recipe as an agent-readable unit | B. Partial | Accept the gap; no new source | `recipe.yml` holds the key, protocols, tier, surface, options, exit codes, fixtures (inputs), servers (prerequisites), and cases (command, expectation, claim). `verified.yml` holds the evidence. The Problem and See Also are prose only. Gap: none of this is published as structured data per recipe. See 3. |
| 2 | A compact catalog | B. Partial | Accept: a compact catalog beside `index.json` | `index.json` is on the site since ADR-0014, but it is 2.4 MB, because it carries every claim. `llms.txt` and the chapter lists cover discovery for an agent that reads Markdown. There is no small catalog for a program. |
| 3 | A structured file per recipe | B. Partial | Accept: `recipes/<key>.json`, generated | `recipes/<key>.md` exists (ADR-0014). There is no JSON. Generated from `recipe.yml` and the verify results, it is a projection of the source, not a copy, so it cannot drift. |
| 4 | Verification as structured data | B. Partial, and wrong on the site | Accept: **priority 0**; ADR required | `verified.yml` records the status, versions, date, platforms and each case's result, but it is not committed (ADR-0012). The site's build has none, so every recipe shows `draft`. |
| 5 | Side-effect classes | D. Reject the authored vocabulary; C. accept two derived facts | Reject, then derive | Every recipe runs only against its own `surl` on the loopback address, in a fresh temporary folder (`verify.py`). So the brief's vocabulary is constant across all 1,000: local-only, and changing nothing outside the temporary folder. An authored field would be 1,000 copies of the same answer, and a guess where it differs. The useful facts can be derived and published: which programs a recipe needs, and whether it writes files. |
| 6 | Prerequisites and retry safety | B. Partial | Accept prerequisites (derived); reject per-operation retry claims | Prerequisites are already in the specification: programs, fixtures and servers. What the factory can prove is that a whole recipe re-runs from scratch, because every verify run is a fresh run on three platforms. It cannot prove that one operation is safe to retry against someone else's server, and must not say so. |
| 7 | An intent and capability layer | A. Exists | Reject a new taxonomy | Chapters are named for the task, not the protocol (Policy/Defaults.md), and every recipe opens with a one-sentence Problem in the reader's words. `llms.txt` lists every chapter with its description. A second taxonomy would have to be kept in step with this one. |
| 8 | Exit codes for diagnosis and recovery | B. Partial | Accept the indexes; reject automated recovery | Every recipe lists its exit codes, and ADR-0004 item 12 already decided on indexes by exit code and option, but only the protocol index was built. "Permitted recovery" is not something any recipe asserts, so the site must not offer it. |
| 9 | Surl and Curl as an execution environment | A. Exists | Accept: document it, add nothing | `verify.py <key>` does exactly the brief's loop: it starts the servers, runs the cases, compares, and writes PASS or FAIL with evidence. `run.sh` and `run.ps1` are generated per recipe. Gap: neither is mentioned to an agent. |
| 10 | An `/ai` entry page | D. Reject the page; C. accept the rules | Reject, fold the rules into `llms.txt` | `llms.txt` is the entry point, and every page links it ("For AI agents"). A second page would be a second entry point. The brief's ten rules belong in its opening, trimmed to what Surly establishes. |
| 11 | `llms.txt` as routing | A. Exists | Keep | Published 2026-12-05 (ADR-0014). It routes and does not repeat the book. At 30 KB it is larger than ideal; moving the protocol list into `protocols.md` would halve it. |
| 12 | Catalog, then recipe, then evidence | A. Exists | Keep | ADR-0004 item 9 and ADR-0014. A test agent went from the root to the right recipe in 4 fetches, with nothing cut off. |
| 13 | No conflicting status signals | B. Partial, **wrong today** | Accept: **priority 0** | See below. |
| Human order | Problem, Solution, Result, … | A. Exists, mostly | Reject the reordering | Problem, Solution (with the printed result and the verified line), Discussion (options, refusals, exit codes), checked claims, See Also and References. The "server view" is a recipe of its own where it matters (*Seeing Both Sides of a Request*), and the C# and MCP versions are recipes of their own, by design (AI.md). |

### The status conflicts (Proposal 13)

What a reader or an agent sees today, from sources that all look authoritative:

1. **The site:** every recipe says "Draft: not yet verified against a released surl and curl", and every checked claim is marked `·`, meaning not recorded.
2. **The site's footer** (`site/page.html`): "Every recipe is a draft until the programs it describes are released." The programs are released: Surl 0.1.16 and Curl 0.4.0-preview.8 are on nuget.org, and ADR-0010 says a version on nuget.org is a release.
3. **The landing page:** "All 1000 are drafts: every claim passes against the programs' current builds". That claim is generated from a build that has no verify results, and it describes builds the book no longer uses.
4. **CI:** the verify workflow runs every recipe on all three platforms and keeps the results only as an artifact. On 2026-12-03 all 24 jobs passed.
5. **ADR-0005, Consequences:** "until Surl and Curl are released, every recipe stays draft". That's true, but it has been overtaken.

The canonical source for status is the verify results for the pinned versions, per ADR-0005 item 4. Every other mention should be generated from them.

## 2. Gaps, by consumer

- **A person:** the wrong status is the only real gap. The cookbook order is sound.
- **An agent that retrieves:** the wrong status, no compact catalog for a program, no exit-code or option lists, no structured recipe file.
- **An agent that executes and evaluates:** the loop exists (`verify.py`, `run.sh`, and the two MCP hosts), but nothing on the site says how to run it. The derived requirements (programs needed, files written) are not published.

## 3. Proposed decision records

- **ADR-0016, the site shows the verify results** (priority 0). `book.yml` downloads the verify artifacts of the latest successful verify run for the commit it is building, or for the same pins, and merges them before `build.py`. Merging the three platforms is simple: a recipe is `verified` when every platform passed, and its line names the platforms. A recipe with no result stays `draft` and says why. The footer, the landing page's status line and ADR-0005's last consequence are rewritten to follow the result instead of stating it. Nothing is committed, so ADR-0012 stands. The alternative, committing `verified.yml`, was rejected there.
- **An amendment to ADR-0014, the machine contract**: `catalog.json` (one line per recipe: key, title, Problem, protocols, surface, tier, options, exit codes, status, and the addresses of its Markdown and JSON; a few hundred kilobytes); `recipes/<key>.json` (the specification as published: metadata, fixtures, servers, cases with claim, command and expectation, each case's result, and the derived requirements); `exit-codes/<n>.md` and `options/<option>.md` (ADR-0004 item 12, finally built); and the opening of `llms.txt` gaining the rules (prefer verified recipes, cite the key, use only options a recipe shows, run a recipe only when your caller allows it, and here is how to run one).
- **No schema change.** Every field above is derived from `recipe.yml` and the verify results. If authored side-effect or retry fields are ever needed, for recipes that touch something outside their temporary folder, that is a schema version with its own record (AI.md, "The schema"). No recipe needs one today.

## 4. Artifacts, validation and tests

New files on the site, all written by `Book/build/machine.py` from the index and the verify results: `catalog.json`, `recipes/<key>.json`, `exit-codes/*.md` and `options/*.md`.

So machine and human output cannot drift apart silently, add `Book/build/tests/test_machine.py`, run in `book.yml` before the site is uploaded. It checks that:

- every recipe in the index has an HTML page, a Markdown file and a JSON file, and nothing else exists;
- each Markdown and JSON file has the same claims, commands and results as the HTML page's table;
- the status in all four places (page, Markdown, JSON and catalog) is identical, and matches the merged verify results;
- every absolute link in `llms.txt`, the lists and the Markdown resolves to a file in the build;
- the discovery files stay small: `llms.txt`, every list and `catalog.json` under fixed limits;
- the JSON validates against a schema file kept beside it.

This also closes a gap in ADR-0014, which shipped without tests.

**Migration:** none. No recipe gains a field.

## 5. Order of work

| Step | Work | Depends on | Size |
|---|---|---|---|
| 1 | ADR-0016: the verify results on the site; status text generated | the author's accept | half a day |
| 2 | `test_machine.py` for what ADR-0014 already publishes | none | 2 hours |
| 3 | `catalog.json`, `recipes/<key>.json`, the exit-code and option lists | step 2 | half a day |
| 4 | The rules and the "check it yourself" path in `llms.txt` and each recipe's Markdown | step 3 | 1 hour |
| 5 | Halve `llms.txt` by moving the protocol list out | none | 30 minutes |

## 6. Documentation to change with it

`site/page.html` (the footer), `site/template.html` and `site.py` (the status line and the "Readable by machines" card), ADR-0005's last consequence (a note pointing to ADR-0016), `Book/llms.txt` (the repository map: point to the catalog), and `Book/build/README.md`.

## Not from the brief, found during the review

Seven leftovers from recipe runs were committed by mistake in batches 4, 9 and 10 (November): `Book/server.key`, `Book/server.pem`, `Book/note.txt`, `Book/out.txt`, `Book/pid`, `Book/pid1` and `Book/surl.out`, plus the untracked `Book/Rogers/` folder. The key is a self-signed test key for 127.0.0.1 that expires 2026-12-21. They should be removed and ignored.
