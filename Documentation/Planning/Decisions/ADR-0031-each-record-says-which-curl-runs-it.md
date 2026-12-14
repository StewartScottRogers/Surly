<!-- Copyright (c) 2026 Stewart Rogers. -->
# ADR-0031: Each record says which curl can run the recipe

## Status

Accepted, 2026-12-13, at the author's "file them" (factory task `mark-recipes-that-need-surlys-own-curl`). Extends ADR-0020.

## Context

An agent that already has upstream curl could not tell which recipes it can use. In a random sample of 80 console recipes run on Windows on 2026-12-13, 77 passed with Surly.Curl 0.4.0-preview.22 and 46 with upstream curl 8.22.0. Of the 34 that failed with upstream curl, 22 reported an unknown scheme or option.

## Decision

1. **A derived field, `curl`, with two values**, in `recipes/<key>.json`, the index entry, the compact Markdown and the schema. `recordVersion` becomes 1.2: a field is added and none changes.
   - `any`: every URL scheme and option the recipe's curl commands use also exists in upstream curl.
   - `surly`: they use a scheme or option only this project's curl has, or the recipe uses no curl command line at all.
2. **C# and agent recipes are always `surly`.** They run `Surly.Curl.Api`, `Surly.Libcurl` or `curl-mcp`; an ordinary curl cannot take their place. A console recipe with a C# program case is treated the same.
3. **What the pinned curl has beyond upstream is read from the program**, into `Book/build/curl-additions.yml` by `Book/build/curl_needed.py`: the schemes and options of `curl --extended-help`, the options `curl --help all` marks `(Curl only)`, and the upstream schemes on `curl --version`'s Protocols line. The options of the curl features in `references/protocols.yml` are added. A URL scheme that is not on the Protocols line is an addition, apart from the four SOCKS proxy schemes. The build stops when the file was made from a different Surly.Curl than the one pinned, so a re-pin regenerates it. No recipe is marked by hand.
4. **The rule reads the recipe, not its results**: the curl commands in setup, seed and cases, and the `-K` configuration files the recipe writes.

## What "any" does not promise

- It does not say the recipe passes with upstream curl. An upstream build can lack HTTP/3, a TLS backend, libssh2 or LDAP, can be older or newer than the curl release this project ports, and can word a message or choose an exit code differently.
- It says nothing about the server: every recipe needs `surl`.
- It does not see a difference in behaviour that no scheme or option shows, such as a header this project's curl adds by itself.
- `surly` errs toward caution: `smb://` is marked because curl 8.23.0 dropped it, although older upstream builds still carry it.

## Alternatives rejected

- **Run every recipe with upstream curl and record the result.** It would be a measurement and not a guess, but it depends on which upstream build is measured, and doubles the verify run. It can be added later beside this field.
- **Mark recipes by hand.** It drifts, and ADR-0020 allows no hand-filled field.

## Consequences

- An agent can filter `index.jsonl` on `"curl":"any"`.
- `Book/build/curl-additions.yml` joins the files a re-pin rewrites.
