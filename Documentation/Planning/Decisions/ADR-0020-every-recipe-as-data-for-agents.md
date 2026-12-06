<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0020: Every recipe is published as data for agents, with its build identity

## Status

Accepted, 2026-12-06, by the author ("address issues" in an outside AI-agent usability assessment). Extends ADR-0004 items 9 and 10 and ADR-0014 (the website's path for machines).

## Context

An outside assessment scored the site 4/10 for dependable autonomous use. Some of its findings were stale: it saw a 990-recipe build of 2026-11-26, and the repository README still said "Skeleton only… the book has not been started". The site already had `llms.txt`, `index.json`, `sitemap.xml` and a Markdown copy of each recipe. Four findings held:

1. Nothing said which source commit a page was built from, or how the repository, the site and the releases relate.
2. There was no schema, no per-recipe data and no line-per-recipe index.
3. How to run a recipe (servers, readiness, timeouts, expected results, cleanup) was only in prose, though `recipe.yml` already holds it.
4. Side effects (listeners, files, credentials, checks turned off, faults) were not stated as data.

## Decision

1. **`recipes/<key>.json`** for every recipe, written by `Book/build/agent.py` from the recipe's `recipe.yml`, its verify result and its rendered page. It holds the fixtures, setup lines, servers with their readiness condition, seed lines, and each case's command, timeout, platforms and expected exit code, stdout, stderr and files. It also holds the lifecycle and cleanup rules `verify.py` follows, the related recipes the text links to, and the recipe's verification, `specSha256` and build identity.
2. **`sideEffects`** in each record, worked out by the build and labelled so: `networkScope` (`loopback-only`, `names-other-hosts-redirected`, `names-other-hosts`), `hostsNamed`, `reservedNamesUsed`, `opensListener`, `writesFiles`, `usesTestCredentials`, `relaxesSecurity`, `injectsFaults` and `needsDotnet`. No field is filled in by hand.
3. **`schema/recipe.schema.json`** (JSON Schema 2020-12) describes a record and an index entry. `recordVersion` changes its major number only when a field is removed or changes meaning. `index.jsonl` holds index.json's entries, one per line. `robots.txt` points at the sitemap.
4. **Build identity:** `index.json`, `llms.txt` and every record name the source commit (`GITHUB_SHA`, or `git rev-parse HEAD`) and the Surl and Curl commits and releases from `pins.yml`. Each recipe page links its JSON as `rel="alternate"`.
5. **Discovery:** the cover has a "For agents" section listing the endpoints, and `llms.txt` opens with one. The repository README says what is published, where its source is, and that `Curl/` and `Surl/` are placeholders.

## Consequences

- An agent can find, run and check a recipe without reading prose. The schema validates all 1,000 records.
- Symptoms, aliases, error fragments and "do not use when" are not added: they would have to be written for each recipe, not derived. That is left for a later decision.
- An MCP resource server over the records, and a benchmark of agent tasks, are also left for later.
