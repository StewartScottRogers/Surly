# dxflrs/garage:v2.6.0 (Part B `s3`)

Pulled image `dxflrs/garage@sha256:4b5a318fc9fe2fbec5d3af590eeafe05d83492e6411266fa0b9e215c20264013` (Rust, AGPL),
single node, `garage.toml` in this folder (SQLite metadata, replication factor 1, region **`garage`**, S3 API on 3900).
The RPC secret is passed as `GARAGE_RPC_SECRET` at run time and never stored.

Scripts here (shared with `docker/versitygw/`), run in `python:3.12.16-slim` with `pip install boto3==1.42.0`:
- `s3-smoke.py <endpoint> <region> <key> <secret> <bucket>`: boto3 (SigV4, path style) put/get, 6 MiB
  `upload_fileobj`, two-part multipart upload, SigV4 presigned GET and the same URL with a tampered signature, wrong secret.
- `s3-chunked.py <host> <port> <region> <key> <secret> <bucket> <object> [tamper]`: a hand-written
  `STREAMING-AWS4-HMAC-SHA256-PAYLOAD` (aws-chunked, signed chunks: 65536 + 4464 + final 0) PUT of 70000 bytes; with
  `tamper` the second chunk signature is altered.

## Run

    docker run -d --name <id>-garage -e GARAGE_RPC_SECRET=$(openssl rand -hex 32) \
      -v "$(cygpath -w $PWD/garage.toml):/etc/garage.toml:ro" -p 127.0.0.1:<P>:3900 dxflrs/garage:v2.6.0
    g(){ docker exec <id>-garage /garage "$@"; }
    ID=$(g status | awk '/NO ROLE/{print $1}'); g layout assign -z dc1 -c 1G $ID; g layout apply --version 1
    g key import --yes -n smoke-key GK000000000000000000000001 0000000000000000000000000000000000000000000000000000000000000001
    g bucket create smoke; g bucket allow --read --write --owner smoke --key smoke-key

(`MSYS_NO_PATHCONV=1` for the `docker` lines in Git Bash. The imported key is a test value.) Clean up with
`docker rm -fv <id>-garage`.

## Smoke results (2026-12-04, port 39650)

| Client | Check | Result |
|---|---|---|
| Git for Windows curl 8.22 | `--aws-sigv4 aws:amz:garage:s3 -u K:S -T file .../smoke/a.txt`, then GET, `?list-type=2` | PUT 200, body back, ListBucketResult with the key |
| WSL curl 8.18 | same GET | 200 |
| Git for Windows curl | wrong secret | 403 `AccessDenied` "Invalid signature" |
| Git for Windows curl | no auth | 403 "Garage does not support anonymous access yet" |
| Git for Windows curl | region `us-east-1` in the scope | 400 `AuthorizationHeaderMalformed` (expected scope `.../garage/s3/aws4_request`) |
| boto3 1.42 (`s3-smoke.py`) | put/get, 6 MiB upload, multipart 5 MiB + 10 B | ok, sizes 6291456 / 5242890 |
| boto3 | SigV4 presigned GET / tampered signature / wrong secret | 200 / 403 / 403 `AccessDenied` |
| `s3-chunked.py` | signed aws-chunked PUT, then GET with curl | 200; SHA-256 of the object equals the 70000 source bytes |
| `s3-chunked.py … tamper` | second chunk signature altered | **400 `InvalidRequest` "Invalid payload signature"**, object not stored |

Gotchas:
- Region must be `garage` (from `s3_region`); a wrong region is a 400, not a 403.
- A fresh node has no layout: S3 calls fail until `layout assign` + `layout apply`.
- `garage key create` prints a random secret; `key import` keeps runs reproducible.
- No TLS; virtual-host style needs `*.s3.garage.localhost` names (use path style).
- boto3 1.42 presigned URLs came out as **SigV2** with region us-east-1 (seen on versitygw); the script forces `signature_version="s3v4"`.
