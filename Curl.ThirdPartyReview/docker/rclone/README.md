# rclone/rclone:1.76.0 (`rclone serve webdav`)

rclone 1.76.0 serving a local folder over WebDAV (Go, `golang.org/x/net/webdav`-based): another real WebDAV server for
the port's `--webdav-*` options (Part B), with Basic auth, class 2 locking, COPY/MOVE with `Overwrite`.
Digest `rclone/rclone@sha256:7cbeec24a44f206067597c0368be4de90ae19a64d5113c7d1938bd737a81e466`, 133 MB.

Run (test password):

    MSYS_NO_PATHCONV=1 docker run -d --name <id>-rclone -p 127.0.0.1:<P>:8080 rclone/rclone:1.76.0 \
      serve webdav /data --addr :8080 --user dav --pass test123

Clean up: `docker rm -fv <id>-rclone`.

## Smoke results (2026-12-04, Git for Windows curl 8.22, `R=http://127.0.0.1:39855`)

| Request | Result |
|---|---|
| no credentials / `-u dav:wrong -X PROPFIND` | 401 / 401 |
| `-u dav:test123 -X MKCOL $R/dir/`; `-T h.txt $R/dir/h.txt`; GET | 201; 201; 200 `hello` |
| `-X COPY -H "Destination: $R/dir/c.txt"` ; `-X MOVE … m.txt` | 201 ; 201 |
| `-X MOVE -H "Overwrite: F"` onto an existing file | 412 |
| `-X PROPFIND -H "Depth: 1"` | 207 (hrefs `/dir/`, `/dir/h.txt`, `/dir/m.txt`); WSL curl 8.18 also 207 |
| `-X LOCK` (exclusive write) | 200, `Lock-Token: <1796425536>` |
| PUT on the locked file without `If:` / with `-H "If: (<token>)"` | **423 Locked** / 201 |
| `-X UNLOCK -H "Lock-Token: <token>"`, then PUT | 204, 201 |
| `-X DELETE $R/dir/` then GET a member | 204, 404 |
| PROPPATCH set dead property `{urn:x-test:}color` | 207, propstat **200 OK** (href `//dir/m.txt`) |
| PROPFIND that property back | 207, propstat **404 Not Found** |

Limits and quirks (useful as server behaviour to compare against, not port findings):
- **Dead properties are accepted and silently dropped**: PROPPATCH says 200 but nothing is stored. Do not use rclone to
  prove a PROPPATCH round trip (Xandikos stores only known properties; see `docker/xandikos`).
- Lock tokens are bare numbers in angle brackets (`<1796425536>`), not `opaquelocktoken:`/`urn:uuid:` URIs.
- The PROPPATCH reply href has a doubled slash (`//dir/m.txt`).
- No `sync-collection` REPORT, no TLS in this run (rclone has `--cert`/`--key`).
