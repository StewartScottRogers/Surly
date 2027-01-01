<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## Where the author stopped, 2027-01-01 (factory closed by Stewart)

- Done and on `master`: the `content-digest` flake fix, published and checked.
- Item 1 below, the full fitness review: not started. No testing was run.
- Waiting on Stewart: may the author use parallel agents for items 1 and 2? This computer has 16 GB and ran low on memory while idle, so start with one agent.
- From Curl (2027-01-01, no release): on macOS some untrusted chains exit 35 where C curl exits 60 (Curl BL-7694). Check the certificate recipes when a release includes the work.

## After 1.0.0

Since 2026-12-31 the book stands on Surl v1.0.0 and Curl v1.0.2: all 1,264 recipes pass on Linux, Windows and macOS (run 52961194650). The hold on new protocols (ADR-0035) ended with the 1.0.0 release.

1. Fitness review: the last one is `DockerServerTests/reports/Curl-Fitness-Review-2026-12-30T1825.md`, a narrow run on Curl v1.0.1. A full one, on all extended protocols and against C curl, has not been run since 2026-12-27.
2. A review by someone other than the author of the recipes marked Revised in `Book/editorial/log.md` since 2026-12-28. The 12 `syslog-memcached` recipes were reviewed and corrected on 2026-12-31; a few small claims there still have no test case.
3. Known: `segments-download-a-file-in-parallel-ranges-in-csharp` hung once on macOS (run 52435379038, `Flaky-Recipes.md`).
4. Stewart: the International Standard Book Number and the copyright registration (ADR-0003). The papers are in `Documentation/Planning/Publishing/`; first decide the "Oh Really Media" name (`Trademark-Search.md`).

## Not planned

Not planned as recipes: Kerberos `--keytab`, DANE that passes, GraphQL, JSON-RPC, Connect, gRPC-Web and OpenAPI, and a Kafka login with a token (Surl does not offer it, Surl ADR-0105).
