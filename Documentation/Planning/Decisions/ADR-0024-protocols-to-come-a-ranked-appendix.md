# ADR-0024: Protocols to Come, a ranked appendix of protocols to add

## Status

Accepted, 2026-12-09, by the author ("1. yes 2. public 3. keep rejected 4. 100"). Feeds ADR-0023: an entry adopted by Surl or Curl gets its triplet of recipes from there.

## Context

The author will keep adding protocols to Surl and Curl, possibly hundreds, and wants one place to pick them from. It should explain each protocol, say why it was chosen, rank them from the most appropriate to the least, and grow with each round of research.

## Decision

1. **A public appendix, "Protocols to Come"**, after The Protocols, in the book and on the website. It lists protocols and oddities that Surl, Curl and the book do not have yet. An oddity is a feature, format or way of working rather than a plain new protocol.
2. **The data is `Book/references/candidate-protocols.yml`.** `build.py` makes the appendix from it, and `site.py` makes the website's section. Nobody edits the generated page.
3. **Each entry says what the protocol is and why it was chosen**, with its URL schemes, its standard, whether it suits Surl, Curl or both, its kind, and the date of the research round that last checked it.
4. **Ranked by a weighted score.** Each entry is scored 1 to 10 on four questions: how many people use it (40%); how much a test wants a stand-in server for it (30%); how open and stable its standard is (15%); and how little work it is to build (15%). The build computes the score, so changing a weight re-ranks the whole list.
5. **Rejected entries stay**, marked `rejected` with the reason, listed after the candidates, so that later research rounds do not propose them again.
6. **The list grows.** Each research round adds entries, re-checks old ones, and updates their `researched` date. When Surl or Curl adopts an entry, it moves to `references/protocols.yml`, and ADR-0023 plans its recipes.

## Consequences

- The first round, on 2026-12-09, has 100 entries: 88 candidates and 12 rejected. The top five are an OpenID Connect provider, Syslog, ACME, an OTLP receiver and Memcached.
- On 2026-12-25 three entries left the list, because Surl has them: the OpenID Connect provider, the OTLP receiver and the WebDAV server. They are in the OAuth 2.0, OpenTelemetry and WebDAV entries of `protocols.yml`. 85 candidates remain. A re-pin checks the list against what the new release offers.
- The scores are judgements. The author may change any of them, or the weights, in the data file.
- Fixing the website's whole-book page to include this appendix showed that the page had lost all the appendices and the references when "Recipes by protocol" was renamed "The Protocols". `site.py` now finds them by the new name.
