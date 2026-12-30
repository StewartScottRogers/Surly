<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## After 1.0.0

Since 2026-12-29 the book is released and stands on Surl v1.0.0 and Curl v1.0.0: all 1,264 recipes pass on Linux, Windows and macOS (run 52637525554), one of them, `http-cancel-a-stuck-transfer`, at the second try. With that, the hold on new protocols (ADR-0035) has ended.

1. Curl v1.0.1: Stewart said yes on 2026-12-29 and Curl has been told; wait for its tag and commit. It fixes BL-7611 (a libcurl upload whose read callback pauses before its first byte can wait for ever) and BL-7612 (a wrong exit code for `coap://` and `dns://` through an HTTP/2 CONNECT-UDP proxy). Neither was found in a recipe. Re-pin when it is out, from the branch `next/1.0.1`, which holds the fix of `http-cancel-a-stuck-transfer`.
2. A new fitness review, on Curl 1.0.1. The last one is `DockerServerTests/reports/Done/Curl-Fitness-Review-2026-12-27T1135.md`; Curl says that its High findings and Medium blockers are fixed, which nobody has checked here.
3. A review by someone other than the author of the 12 `syslog-memcached` recipes and of those marked Revised in `Book/editorial/log.md` since 2026-12-28.
4. Known: `segments-download-a-file-in-parallel-ranges-in-csharp` hung once on macOS (run 52435379038, `Flaky-Recipes.md`).
5. Stewart: the International Standard Book Number and the copyright registration (ADR-0003).

## Not planned

Not planned as recipes: Kerberos `--keytab`, DANE that passes, GraphQL, JSON-RPC, Connect, gRPC-Web and OpenAPI, and a Kafka login with a token (Surl does not offer it, Surl ADR-0105).
