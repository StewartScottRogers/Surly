<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0014: The website has a path for agents: llms.txt, chapter lists, and every recipe as Markdown

## Status

Accepted, 2026-12-05, at the author's request ("Make Surly reliably discoverable and retrievable by AI agents"). Carries ADR-0004 items 9 and 10 from the repository onto the published website.

Item 3 is amended by ADR-0027: a recipe's Markdown is now compact data generated from `recipe.yml`, not the page's prose.

## Context

ADR-0004 says an AI reads the machine index and then one recipe, never the book, and that `llms.txt` maps what exists. Both were in the repository only. The website (`https://stewartscottrogers.github.io/Surly/`) published neither, and an external retrieval test showed the gap: a fetch tool given only the root address found the landing page and its links, but the deeper pages did not come back usable.

What the site served on 2026-12-05:

- `contents.html` was 1.0 MB and `book.html` 0.7 MB. Fetch tools that turn a page into text cut it off long before that, so the list of recipes an agent needs was mostly lost.
- A recipe page was 11 KB of HTML, of which about a third was text; it was readable, but an agent had no small list to find it from.
- There was no `llms.txt`, `sitemap.xml` or `index.json` on the site, though the landing page promised "an index of every recipe".

## Decision

1. **`llms.txt` at the site root**, in the llms.txt form (llmstxt.org, which allows a site under a subpath). It says how to use the site without reading the whole book, then lists every chapter and every protocol, each with a link to a small Markdown list. It is about 30 KB.
2. **A Markdown list per chapter and per protocol** (`chapters/<part>/<chapter>.md`, `protocols/<scheme>.md`): each recipe's title, link, Problem, surface, protocols and status. A protocol with more than 60 recipes lists its chapters instead, so no list is over about 30 KB.
3. **Every recipe as Markdown** (`recipes/<key>.md`), converted from the same rendered HTML as its page: a header of facts (key, status and what it means, the versions last verified against, surface, protocols, chapter, the web page, the source and its test specification), then Problem, Solution, Discussion, the checked claims as a numbered list of claim, command and result, See Also and the references it cites. Links are absolute, so a file read on its own still leads somewhere.
4. **`index.json` on the site**: the machine index with absolute addresses for each recipe's Markdown, page, source and test specification. It is large (about 2.5 MB), and `llms.txt` says it is for a program that filters it.
5. **`sitemap.xml`** with every page (sitemaps.org).
6. **Every page points to the path.** Each HTML page has `<link rel="alternate" type="text/markdown">` to its Markdown (a recipe) or to `llms.txt`, and a "For AI agents" link in the top bar, so even a fetch that keeps only the first part of a page finds it. A recipe page also links "This recipe as Markdown" beside its breadcrumbs.
7. **The contents page is lighter.** Its search reads each recipe's title and Problem from the page itself instead of from a copy in an attribute, which takes the page from 1.0 MB to about 0.76 MB.
8. **It is generated, not written.** `Book/build/machine.py` writes all of it from the build's index and rendered pages, and `site.py` calls it, so it is always in step with the book.

## Alternatives rejected

- **A `robots.txt`.** A project site lives under `/Surly/`, and crawlers read `robots.txt` only at the host's root, which this repository does not control. The sitemap is linked from the landing page instead.
- **Splitting `contents.html` into a page per part.** It would help a browser a little, and an agent not at all: the Markdown lists are smaller still, and the HTML contents stays one searchable page for people.
- **Markdown written by hand, or from the AsciiDoc source.** By hand it would drift from the book. From the source, it would lose what the build adds: the claims table with its results, resolved cross-references and the cited references.

## Consequences

- The status an agent reads is the status the site shows. The site's build does not run verify, so a recipe shows `draft` on the site unless the build had its `verified.yml`. Bringing the verify results onto the site is a separate decision.
- A new kind of page on the site needs a line in `llms.txt`, written by `machine.py`.
