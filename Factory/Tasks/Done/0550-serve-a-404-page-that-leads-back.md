# Serve a 404 page that leads back to the index
key: serve-a-404-page-that-leads-back
kind: factory
depends: []
status: done
## Why
A wrong address on the site gives GitHub's own 404 page: 9 KB of HTML, most of it inline images, with no link into the book. An agent that guesses a key or a path learns nothing from it. GitHub Pages serves a `404.html` from the site's root instead when there is one.
## Acceptance
- [x] `site.py` writes `404.html`: a few lines that name `llms.txt`, the index and the pattern of a recipe's address, with absolute links, because the page is served at any depth
- [x] It is `noindex` and not in the sitemap
- [x] It is readable as text: no script is needed, and the links come before any decoration
- [x] `lint.py`, `verify.py` and `build.py` pass on the existing recipes
## Log
- 2026-12-13 planner (interactive, at the author's "file them"): written from an AI-agent usability audit of the published site.
- 2026-12-13 planner (interactive): the shift's time ended before this task, so it was done by hand: `write_not_found_page` in `site.py`. The cover's list for agents also names `index-small.json`, which 0549 could not change.
