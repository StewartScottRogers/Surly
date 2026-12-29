<!-- Copyright (c) 2026 Stewart Rogers. -->
# In progress

Work that is started and not finished. Update it when work stops or moves on, and delete an entry when it is done.

## The road to 1.0.0

The book's stage is `released` since 2026-12-29. Left is Surl and Curl 1.0.0 and the book on them; no new protocols until then (ADR-0035).

1. Every recipe verified on all three platforms at the first try. Known: `segments-download-a-file-in-parallel-ranges-in-csharp` hung once on macOS (run 52435379038, `Flaky-Recipes.md`).
2. Curl: the High findings of `DockerServerTests/reports/Done/Curl-Fitness-Review-2026-12-27T1135.md` fixed (Curl says all six, and the Medium blockers, are in v0.4.0-preview.33; not checked here). Then a new fitness review, on 1.0.0, that says "ready for release". Reported 2026-12-29: a small `-F` body is sent apart from its head, which makes `http-post-a-form-with-curl-mime` need a second try now and then.
3. Surl and Curl: 1.0.0. Surl: only the tests of its pull request 285 are left (2026-12-29); Stewart has said it may be published when they pass. Curl is preparing it (asked to number it 1.0.0, not 0.4.0) and sends its tag and commit; its own tests do not run on macOS (its largest gap, by its own account). The tag is Stewart's decision.
4. The book, at that re-pin: take "preview releases" out of `Book/site/template.html` and `Book/front-matter/colophon.adoc`, the `--prerelease` note out of `Book/build/machine.py`, and move Surl's report of 2026-12-29 to `Bug-Reports/Completed/` (fixed in 1.0.0; keep our own clean-up of the CA store, since Surl's runs only at the next start). Then: start from the branch `next/1.0.0`, which holds changes that wait for the next verify run. Re-pin to those versions, and a review by someone other than the author of the 12 `syslog-memcached` recipes and of those marked Revised in `Book/editorial/log.md` since 2026-12-28.
5. Stewart: the International Standard Book Number and the copyright registration (ADR-0003).

## Not planned

Not planned as recipes: Kerberos `--keytab`, DANE that passes, GraphQL, JSON-RPC, Connect, gRPC-Web and OpenAPI, and a Kafka login with a token (Surl does not offer it, Surl ADR-0105).
