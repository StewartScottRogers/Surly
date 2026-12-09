# ADR-0023: Every protocol has a triplet of recipes, and the book grows with the protocols

## Status

Accepted, 2026-12-09, by the author ("1. three, 2. each one needs its own triplet, 3. yes, 4. start right away"). Extends ADR-0009; supersedes its item 4 for the rows this decision adds.

## Context

On 2026-12-09 the pinned programs (Surl v0.1.18, Curl v0.4.0-preview.15) listed 68 URL schemes between them, and Curl's `--extended-help` listed about 30 more features that have no scheme of their own (graphql, jsonrpc, sse, oauth2, wireguard and others). Six schemes had no recipe at all (ipfs, ipns, gophers, socks4a, abfs, abfss), and three had only one (pop3s, amqp1s, mqtt5s). The author will add more protocols over time, possibly hundreds, and wants the book to cover each of them well.

## Decision

1. **The minimum is one triplet for each protocol.** Every protocol gets at least three recipes: the same task on the console, in C# and from an agent (ADR-0008, ADR-0009 item 2), linked by a shared `triplet` id. More recipes are welcome. There is no upper limit, and ADR-0009's "about 1,000" becomes a floor, not a cap.
2. **A protocol is each of these:**
   - each URL scheme that `surl -V` lists, original or extended;
   - each URL scheme that `curl --version` or `curl --extended-help` lists;
   - each feature with no scheme that `curl --extended-help` lists.
3. **A secure variant is a protocol of its own.** https, ftps, smtps, rediss, amqp1s, mqtt5s, coaps and the others each get their own triplet, even where the only difference is TLS. mqtt5+ws and mcp+stdio count as their own protocols too.
4. **A recipe covers a protocol** when the protocol is in the recipe's `protocols` in `editorial/plan.yml`, and the recipe uses the protocol's URL scheme or option in its steps.
5. **The book grows with the protocols.** At every re-pin, the factory compares the programs' lists (item 2) with the book. Every protocol below the minimum gets planned rows in `editorial/plan.yml`, and the factory writes them.
6. **Thin or unclear coverage is grown too.** When a protocol's recipes leave a reader's real task unanswered, or don't make clear how to use the protocol, the factory plans more recipes for it, even if it already meets the minimum.
7. **Writing starts right away.** The rows from items 5 and 6 need no approval from the author before they are written. The author still sees them in the batch's sample review (ADR-0009 item 5).

## Consequences

- `Factory/Policy/Gates.md` adds a coverage check to the verify gate: a re-pin is not done until every protocol has its triplet, or planned rows for it in `plan.yml`.
- When this decision was made, 6 protocols had no recipes, 3 had one, and the features without a scheme had few or none. Each of them needs rows.
- `Book/build/coverage.py` lists the protocols below the minimum and exits 1 while there are any. Its first run, on 2026-12-09, found 113 protocols, 55 with a triplet, and 58 below the minimum: 10 original schemes, 4 extended schemes, and 44 features with no scheme.
- A feature with no scheme, such as graphql, is named in a recipe's `protocols` like a scheme, so `references/protocols.yml` (which lint checks) needs an entry for each one before its recipes are written.
