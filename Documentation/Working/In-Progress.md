<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## After 1.0.0

Since 2026-12-31 the book stands on Surl v1.0.0 and Curl v1.0.2: all 1,264 recipes pass on Linux, Windows and macOS (run 52961194650). The hold on new protocols (ADR-0035) ended with the 1.0.0 release.

1. Fitness review: the last one is `DockerServerTests/reports/Curl-Fitness-Review-2026-12-30T1825.md`, a narrow run on Curl v1.0.1. A full one, on all extended protocols and against C curl, has not been run since 2026-12-27.
2. A review by someone other than the author of the 12 `syslog-memcached` recipes and of those marked Revised in `Book/editorial/log.md` since 2026-12-28.
3. Known: `segments-download-a-file-in-parallel-ranges-in-csharp` hung once on macOS (run 52435379038, `Flaky-Recipes.md`).
4. Stewart: the International Standard Book Number and the copyright registration (ADR-0003).
5. Waiting for Stewart's yes (asked 2026-12-31, from ohreallymedia's request): a credit on the front page. Proposed: "Surly would not exist without curl. Daniel Stenberg created curl and libcurl and leads the project; hundreds of people have contributed to them. Surl and Curl are separate programs, not affiliated with or endorsed by the curl project."

## Not planned

Not planned as recipes: Kerberos `--keytab`, DANE that passes, GraphQL, JSON-RPC, Connect, gRPC-Web and OpenAPI, and a Kafka login with a token (Surl does not offer it, Surl ADR-0105).
