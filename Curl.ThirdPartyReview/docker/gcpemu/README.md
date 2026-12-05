# linuxuser586/gcpemu:0.17.0 (Part B `gs`)

Pulled image `linuxuser586/gcpemu@sha256:d892a2434ba6f65e08efda428b48ea7cbc69b3d9741114086be578fab5223364` (Go,
Apache-2.0, "Google Cloud Platform Emulator"). Only the `gcs` and `iam` services are used: the Cloud Storage JSON API
(`/storage/v1/...`) and the **XML API** (`/<bucket>/<object>`) on port 4443, both plain HTTP. HMAC keys are created
through the JSON API and **really checked** on the XML API (proven below, both AWS4 and GOOG4 signatures).

## Run

    MSYS_NO_PATHCONV=1 docker run -d --name <id>-gcp -p 127.0.0.1:<P>:4443 -p 127.0.0.1:<P+1>:4562 \
      linuxuser586/gcpemu:0.17.0 start --services gcs,iam --iam-mode enforce --offline --ephemeral \
      --console=false --i-understand-this-is-insecure

Setup (no auth needed: unauthenticated JSON calls run as the default principal `user:dev@example.com`):

    curl -X POST -H 'Content-Type: application/json' -d '{"name":"smokebkt"}' "http://127.0.0.1:<P>/storage/v1/b?project=smoke-proj"
    curl -X POST -H 'Content-Type: application/json' -d '{"accountId":"smoke-sa"}' "http://127.0.0.1:<P+1>/iam/v1/projects/smoke-proj/serviceAccounts"
    curl -X POST "http://127.0.0.1:<P>/storage/v1/projects/smoke-proj/hmacKeys?serviceAccountEmail=smoke-sa@smoke-proj.iam.gserviceaccount.com"
        -> metadata.accessId (GOOG1E…) + secret (random per run)
    curl -X PUT -H 'Content-Type: application/json' -d '{"bindings":[{"role":"roles/storage.objectAdmin","members":["serviceAccount:smoke-sa@smoke-proj.iam.gserviceaccount.com"]}]}' \
      http://127.0.0.1:<P>/storage/v1/b/smokebkt/iam

Project ids must look real (6-30 chars; `p1` -> 400 "Invalid project ID"). Clean up with `docker rm -fv <id>-gcp`.

## Smoke results (2026-12-04, port 39690), Git for Windows curl 8.22 unless noted

| Check | Result |
|---|---|
| `--aws-sigv4 aws:amz:auto:s3 -u ID:SECRET -T f .../smokebkt/o1.txt`, then GET | PUT 200, GET 200 `hello gcs` |
| same, wrong secret | **403 `SignatureDoesNotMatch`** |
| `--aws-sigv4 goog:goog:auto:storage -H 'x-goog-content-sha256: UNSIGNED-PAYLOAD'` PUT / GET (Git and WSL curl) | 200 / 200 |
| same, wrong secret / unknown access id | **403 `SignatureDoesNotMatch`** / 403 `InvalidAccessKeyId` |
| key set `INACTIVE` (PUT `.../hmacKeys/<id>` `{"state":"INACTIVE"}`), then GET | 403 `InvalidAccessKeyId` "…is not active" |
| `--aws-sigv4 goog:goog:auto:storage` **without** the header (Git and WSL curl) | 403 `SignatureDoesNotMatch` (see below) |
| `goog4.py` (independent GOOG4 signer): payload `UNSIGNED-PAYLOAD` / with `x-goog-content-sha256` / hash of empty body | 200 / 200 / 403 |
| JSON API with `Authorization: Bearer garbage` | 401 "Expected OAuth 2 access token" |

Verdict on the HMAC claim: **proven**. A wrong secret, an unknown id and an inactive key are all refused.

Limits and gotchas:
- **GOOG4 payload hash:** without `x-goog-content-sha256`, gcpemu only accepts `UNSIGNED-PAYLOAD` as the canonical
  payload line. C curl (8.18 and 8.22) signs the SHA-256 of the body instead, so plain
  `--aws-sigv4 goog:goog:auto:storage` gets 403 here. Add `-H 'x-goog-content-sha256: UNSIGNED-PAYLOAD'` (curl then
  signs that header and value), or a real hash. Whether real GCS behaves the same is not verified.
- `--aws-sigv4 goog:goog4:…` is wrong: curl appends the `4` itself (`GOOG44-HMAC-SHA256`, `X-Goog4-Date`).
- **Anonymous requests are not refused**: they run as `--default-principal` (`user:dev@example.com`, owner), even with
  `--iam-mode enforce`. Only a *bad* credential is refused. Test "no credentials" behaviour elsewhere.
- No TLS on 4443 (Schannel handshake on it fails). The admin token printed in the log is per run.
- `--ephemeral`: state is lost on stop; the HMAC secret is new every run.
