# Serve a 404 page that leads back to the index
key: serve-a-404-page-that-leads-back
kind: factory
depends: []
status: ready
## Why
A wrong address on the site gives GitHub's own 404 page: 9 KB of HTML, most of it inline images, with no link into the book. An agent that guesses a key or a path learns nothing from it. GitHub Pages serves a `404.html` from the site's root instead when there is one.
## Acceptance
- [ ] `site.py` writes `404.html`: a few lines that name `llms.txt`, the index and the pattern of a recipe's address, with absolute links, because the page is served at any depth
- [ ] It is `noindex` and not in the sitemap
- [ ] It is readable as text: no script is needed, and the links come before any decoration
- [ ] `lint.py`, `verify.py` and `build.py` pass on the existing recipes
## Log
- 2026-12-13 planner (interactive, at the author's "file them"): written from an AI-agent usability audit of the published site.
