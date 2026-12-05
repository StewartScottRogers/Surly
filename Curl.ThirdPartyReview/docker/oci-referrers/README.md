# OCI registries for the referrers API (Part B `oci`)

Pulled images, no build, no auth. `oci-smoke.sh <base-url>` drives the distribution API with Git for Windows curl:
two monolithic blob uploads (POST + PUT `?digest=`), manifest PUT by tag, a referrer manifest (with `subject` and
`artifactType`) PUT by digest, then GET manifest, GET blob, tags/list, `GET /v2/<repo>/referrers/<digest>`, the
`?artifactType=` filter and a missing tag.

| Image | Run | Referrers |
|---|---|---|
| `ghcr.io/project-zot/zot-linux-amd64:v2.1.23` | `docker run -d --name <id>-zot -p 127.0.0.1:<P>:5000 ghcr.io/project-zot/zot-linux-amd64:v2.1.23` | yes: `OCI-Subject` on the PUT, index with `artifactType`, `OCI-Filters-Applied: artifactType` |
| `ghcr.io/olareg/olareg:v0.2.2` | `docker run -d --name <id>-olareg -p 127.0.0.1:<P>:5000 ghcr.io/olareg/olareg:v0.2.2 serve --store-type mem` | yes, same results as zot |
| `registry:3.1.2` | `docker run -d --name <id>-reg3 -p 127.0.0.1:<P>:5000 registry:3.1.2` | **no**: no `OCI-Subject`, referrers -> `404 page not found` (tests the client's tag-schema fallback) |

Smoke 2026-12-02 (all three): blob PUT 201 x2, manifest PUT 201, referrer PUT 201, blob body `hello oci`,
tags `["v1"]`, missing tag 404 `MANIFEST_UNKNOWN` (message text differs per server). WSL curl `/v2/` -> 200.

Gotchas:
- olareg's delete APIs are off by default (DELETE -> 405); add `--api-delete`.
- zot's default config logs trivy/extension warnings at start; harmless.
- registry 3 drops schema1 and still has no referrers endpoint.

Re-checked 2026-12-04: `oci-smoke.sh` on all three: same results (zot/olareg `OCI-Subject` + `OCI-Filters-Applied`, registry:3.1.2 referrers 404).
