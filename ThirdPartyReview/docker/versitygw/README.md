# versity/versitygw:v1.11.0 (Part B `s3`)

Pulled image `versity/versitygw@sha256:8319a530d08d537426e2f855bae5280709795dc73a3f0c347973ef915d6343c5` (Go,
Apache-2.0): an S3 gateway over a POSIX directory. A third S3 implementation beside Garage and the earlier ones, with
strict SigV4 checking including **streaming signed chunks** (`STREAMING-AWS4-HMAC-SHA256-PAYLOAD`, aws-chunked).
Its signature errors echo the server's `StringToSign` and `CanonicalRequest`, which makes signing bugs easy to read.

## Run

    MSYS_NO_PATHCONV=1 docker run -d --name <id>-vgw -e ROOT_ACCESS_KEY=smokeuser -e ROOT_SECRET_KEY=smokesecret123 \
      -p 127.0.0.1:<P>:7070 --entrypoint sh versity/versitygw:v1.11.0 \
      -c 'mkdir -p /tmp/vgw && exec versitygw --port :7070 --region us-east-1 posix /tmp/vgw'

(Credentials are test values.) No bucket exists at start: create one (`s3-smoke.py` does, or
`curl --aws-sigv4 aws:amz:us-east-1:s3 -u smokeuser:smokesecret123 -X PUT http://127.0.0.1:<P>/smoke`).
Clean up with `docker rm -fv <id>-vgw`.

Smoke scripts: `docker/garage/s3-smoke.py` and `docker/garage/s3-chunked.py` (see that README), in
`python:3.12.16-slim` + `boto3==1.42.0`, endpoint `http://host.docker.internal:<P>`.

## Smoke results (2026-12-04, port 39680)

| Client | Check | Result |
|---|---|---|
| boto3 1.42 (`s3-smoke.py`, region us-east-1) | create bucket, put/get, 6 MiB upload, multipart 5 MiB + 10 B | ok, sizes 6291456 / 5242890 |
| boto3 | SigV4 presigned GET / tampered signature / wrong secret | 200 / 403 / 403 `SignatureDoesNotMatch` |
| `s3-chunked.py` | signed aws-chunked PUT 70000 bytes; GET with Git curl | 200; SHA-256 equals the source |
| `s3-chunked.py … tamper` | second chunk signature altered | **403 `SignatureDoesNotMatch`**, object not stored |
| Git for Windows curl 8.22 | `--aws-sigv4 aws:amz:us-east-1:s3 -u smokeuser:smokesecret123 -T file .../smoke/curl.txt` | PUT 200 |
| Git for Windows curl | wrong secret | 403 `SignatureDoesNotMatch` with `StringToSign` / `CanonicalRequest` in the body |
| Git for Windows curl | no auth | 403 `AccessDenied` |

Gotchas:
- The image entrypoint needs either arguments or `VGW_BACKEND`; the posix backend directory must exist, hence the
  `sh -c` wrapper.
- boto3 1.42 presigned with **SigV2** here (region us-east-1) unless `signature_version="s3v4"`; versitygw rejects SigV2 with
  400 "The authorization mechanism you have provided is not supported".
- No TLS configured (versitygw has `--cert`/`--key` if needed). Data lives in the container (`/tmp/vgw`).
