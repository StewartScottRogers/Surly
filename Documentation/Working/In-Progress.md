<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## The road to released

The rule for `released` is in `Book/book.yml`; no new protocols until then (ADR-0035, 2026-12-29).

1. Every recipe verified on all three platforms at the first try. Known: `segments-download-a-file-in-parallel-ranges-in-csharp` hung once on macOS (run 52435379038, `Flaky-Recipes.md`).
2. Curl: the High findings of `DockerServerTests/reports/Done/Curl-Fitness-Review-2026-12-27T1135.md` fixed (six on that day; later releases not checked), then a new fitness review that says "ready for release".
3. Surl and Curl: a version that is not a preview. The tag is Stewart's decision.
4. The book: re-pin to those versions, and a review by someone other than the author of the 12 `syslog-memcached` recipes and of those marked Revised in `Book/editorial/log.md` since 2026-12-28.
5. Stewart: accept the 12 recipes, the International Standard Book Number and the copyright registration (ADR-0003), and say yes. Then `stage: released`, and a message to ohreallymedia.

## Re-pin to Curl v0.4.0-preview.34

Branch `verify-run/curl-34`. Done: the pins, the three `masque-serve-a-masque-proxy` recipes give the login in the template, the CoAP recipes with a PUT pass. Next: read the CI run, correct what Curl's 57 other fixes changed, merge, answer Curl's release message, and delete this section.

Not planned as recipes: Kerberos `--keytab`, DANE that passes, GraphQL, JSON-RPC, Connect, gRPC-Web and OpenAPI, and a Kafka login with a token (Surl does not offer it, Surl ADR-0105).
