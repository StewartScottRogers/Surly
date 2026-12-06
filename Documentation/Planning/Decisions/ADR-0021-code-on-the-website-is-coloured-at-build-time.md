<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0021: Code on the website is coloured when the site is built

## Status

Accepted, 2026-12-06, by the author ("Please color code all C# code examples"; asked whether to include the other languages, "all code").

## Context

Asciidoctor tagged every listing with its language (C#, shell, PowerShell, JSON, YAML, C, awk), but the site loaded no highlighter, so all code showed in one colour.

## Decision

1. `Book/build/highlight.py` colours every listing in a known language with Pygments (BSD licence) when `site.py` builds the recipe pages and the one-page book. Pages load no script for it. Plain-text listings (program output, files) stay plain. A C# file-based app's `#:package`, `#:sdk` and `#:project` lines are coloured as directives.
2. `site/surly.css` gives the tokens the book's palette, in light and dark mode. Every colour has at least 5:1 contrast on its background. Keywords are also bold and comments italic, so the code reads without telling colours apart.
3. The Markdown and JSON copies for agents are made from the uncoloured HTML.
4. `.github/workflows/book.yml` installs Pygments. A local build without it leaves the code plain and says so.

## Consequences

- 2,623 listings are coloured. The text of every listing is unchanged; the build was checked page by page against the uncoloured rendering.
- Pygments leaves some characters inside nested C# interpolated strings uncoloured. They show in the normal ink colour.
