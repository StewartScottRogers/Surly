# andrewgaul/s3proxy:4.3.0

S3 API server with strict signature checking, for the port's `s3` extended protocol. Second S3 implementation next
to SeaweedFS and pgsty/minio. Apache-2.0. No build: the image is used as is.

- Port: 80/tcp (plain HTTP). Path-style URLs (`http://host:port/bucket/key`).
- Auth: `S3PROXY_AUTHORIZATION=aws-v2-or-v4` checks SigV4 (header and presigned query) and SigV2. Test key pair below.
- Backend: `JCLOUDS_PROVIDER=transient` (in memory, lost on restart). For files on disk use
  `JCLOUDS_PROVIDER=filesystem -e JCLOUDS_FILESYSTEM_BASEDIR=/data`.
- `S3PROXY_ENDPOINT` must be `http://0.0.0.0:80` or the server listens only inside the container.

Run:

```
docker run -d --name s3proxy -p 127.0.0.1:<PORT>:80 -e S3PROXY_AUTHORIZATION=aws-v2-or-v4 \
  -e S3PROXY_IDENTITY=AKREVIEW -e S3PROXY_CREDENTIAL=reviewsecret -e JCLOUDS_PROVIDER=transient \
  -e S3PROXY_ENDPOINT=http://0.0.0.0:80 andrewgaul/s3proxy:4.3.0
```

Smoke (Git for Windows curl 8.22, 2026-12-02, all as expected):

```
C="/c/Program Files/Git/ucrt64/bin/curl.exe"; SV=(--aws-sigv4 "aws:amz:us-east-1:s3" --user AKREVIEW:reviewsecret)
"$C" -X PUT "${SV[@]}" http://127.0.0.1:<PORT>/bkt1                     # 200 (bucket created)
"$C" -T b.txt "${SV[@]}" http://127.0.0.1:<PORT>/bkt1/b.txt             # 200
"$C" "${SV[@]}" http://127.0.0.1:<PORT>/bkt1/b.txt                      # 200, body
"$C" "${SV[@]}" "http://127.0.0.1:<PORT>/bkt1?list-type=2"              # 200, ListBucketResult
"$C" --aws-sigv4 "aws:amz:us-east-1:s3" --user AKREVIEW:wrong http://127.0.0.1:<PORT>/bkt1/b.txt   # 403 SignatureDoesNotMatch
"$C" http://127.0.0.1:<PORT>/bkt1/b.txt                                 # 403 (anonymous)
"$C" "$(python -I presign.py http://127.0.0.1:<PORT> /bkt1/b.txt AKREVIEW reviewsecret)"   # 200; change one signature char: 403
```

WSL curl 8.18 GET with the same `--aws-sigv4` options: 200.

Gotchas:

- The 403 body for a bad signature includes the server's `StringToSign` and `CanonicalRequest`: compare them with what
  the port signed to find the difference.
- A wrong `x-amz-content-sha256` gets 400 `XAmzContentSHA256Mismatch`, so the payload hash is checked too.
- `aws-chunked` streaming uploads (`STREAMING-AWS4-HMAC-SHA256-PAYLOAD`) are supported by the server but were not
  smoke-tested: reference curl cannot send them.
- In Git Bash run `presign.py` with `MSYS_NO_PATHCONV=1`, or `/bkt1/b.txt` becomes a Windows path.
