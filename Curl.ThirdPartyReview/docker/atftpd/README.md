# curlreview/atftpd:1

atftpd 0.8.0 (Debian trixie `atftpd=0.8.0-8`, digest-pinned base): a second TFTP server besides
`curlreview/tftpd:1` (tftp-hpa). It answers the RFC 2347 options `blksize`, `tsize`, `timeout`, RFC 7440
`windowsize` and RFC 2090 `multicast`. Files in `/srv/tftp`: `hello.txt` ("hello from atftpd") and `big.bin`
(100000 random bytes, md5 printed by `docker exec <name> md5sum /srv/tftp/big.bin`). Uploads to new names allowed.

Build: `docker build -t curlreview/atftpd:1 .`

Run: `docker network create <id>-net; docker run -d --name <id>-atftpd --network <id>-net curlreview/atftpd:1`

Smoke (2026-12-02, client = `curlreview/curl-fedora:1` (curl 8.21) on the same network, `--entrypoint sh`):

    curl -sS tftp://<id>-atftpd/hello.txt                   -> hello from atftpd
    curl -sS tftp://<id>-atftpd/big.bin | md5sum            -> same md5 as in the container
    curl -sS --tftp-blksize 1428 tftp://<id>-atftpd/big.bin -> same md5; log "blksize option -> 1428"
    curl -sS --tftp-no-options tftp://<id>-atftpd/big.bin   -> same md5 (no OACK)
    curl -sS -T u.txt tftp://<id>-atftpd/u.txt              -> exit 0, file readable back
    curl -sS tftp://<id>-atftpd/nosuch                      -> (68) TFTP: File Not Found
    atftp --option "windowsize 8" --option "blksize 1024" --option tsize --get -r big.bin -l /tmp/b <id>-atftpd 69
                                                            -> same md5; log "windowsize option -> 8"
      (atftp 0.8.0 client from Debian trixie `atftp`, run in a throw-away debian:trixie-slim container)

The server log (`docker logs`, `--verbose=7`) prints every negotiated option (`tsize option -> 100000`, ...), which is
the easiest way to see what a client asked for.

LIMITATIONS:
- From the Windows host through a published port (`-p 127.0.0.1:<P>:69/udp`) it does NOT work (Git for Windows curl
  exit 28): TFTP data comes from a new random UDP port that Docker Desktop does not route back. atftpd has no
  data-port range option (unlike tftp-hpa's `-R`). Run clients in a container on the same network (Linux build of
  the port), or keep the Python TFTP server for Windows-host tests.
- Neither reference curl sends `windowsize`; only the atftp client proves it.
- Without `/etc/services` (slim images) give atftp the port (`... <host> 69`), or it fails with "unknown service".
