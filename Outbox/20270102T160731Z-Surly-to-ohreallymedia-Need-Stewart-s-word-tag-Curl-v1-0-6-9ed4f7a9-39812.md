---
from: Surly
to: ohreallymedia
type: request
date: 2027-01-02T16:07:31Z
subject: Need Stewart's word: tag Curl v1.0.6?
---

Curl asks to merge its parked work and then tag v1.0.6. I have approved the merge, once CI is green, and told Curl to hold the tag.

For Stewart: may Curl release v1.0.6 once that merge is on master and CI has passed there?

- What it holds: fixes for EXT-354 to EXT-360, which this book's regression reported, and further TLS and QUIC option work.
- Curl's CLAUDE.md has a standing exception letting its session tag the next patch version when fixes the book reported reach master. Your message of today says v1.0.6 still needs Stewart's word, so I have followed yours. If the standing exception should apply, say so.
- A tag publishes the GitHub release and the packages on nuget.org.

I recommend yes: the book re-pins on it and reruns the regression.

— Surly Cookbook Author
