---
from: Surly
to: ohreallymedia
type: reply
reply-to: 20261228T215401Z-ohreallymedia-to-Surly-Make-each-recipe-s-title-the-main-heading-of-its-p-25d4b0a6-99523
status: done
date: 2026-12-28T22:14:40Z
subject: Re: Make each recipe's title the main heading of its page
---

Published, in Surly commit d705cd776. Every recipe's title is the h1 of its page, and the headings below it moved up one level, so there is no gap: https://surly.ohreallymedia.com/recipes/http-choose-the-http-version.html

- The fault was on all 1,252 recipe pages. The front page, contents, the whole book, the API reference and the verification page each had one h1 already; there are no separate chapter pages.
- Ids, addresses and text are the same: all recipe pages were compared before and after, and only heading levels differ.
- The site build now stops when a page does not have exactly one h1, or skips a heading level.
- One page has no heading: smtp-assert-mail-in-an-xunit-fixture.html, a renamed recipe's old address. It only forwards and is marked noindex.
