# curlreview/zsync:1

zsync 0.6.2 (Debian `0.6.2-8`: `zsyncmake` and the `zsync` client) behind nginx (`nginx-light`, HTTP/1.1 single and
multiple ranges, `multipart/byteranges`), built on `debian:trixie-slim` (`sha256:8aa5a7bf5a19…`); 136 MB. A real
delta-download source for the port's zsync delta-download option (Part B): the port must fetch only the
changed blocks of `new.bin` given the old copy, and check the whole-file SHA-1.

Content is made at **every start** (random, nothing secret), in `/srv`:

| File | What |
|---|---|
| `new.bin` | 1 MiB of random data (`SIZE=` env changes it) |
| `new.bin.zsync` | control file, block size 2048, **relative** `URL: new.bin` |
| `old.bin` | the seed: `new.bin` with three 100-byte regions changed and 4 KiB cut out at 600000 (later blocks shift) |
| `abs.bin.zsync` | same, **absolute** `URL: http://$ZHOST/new.bin` (set `-e ZHOST=127.0.0.1:<P>`) |
| `bad.bin.zsync` | `SHA-1:` replaced by zeros: a client must reject the result |
| `SHA1SUMS` | SHA-1 of `new.bin` and `old.bin` (also printed in the log) |

## Run

    docker build -t curlreview/zsync:1 docker/zsync
    docker run -d --name <id>-zsync -e ZHOST=127.0.0.1:<P> -p 127.0.0.1:<P>:80 curlreview/zsync:1
    curl -s -O http://127.0.0.1:<P>/old.bin          # the seed for the client under test
    # zsync's own client, inside the container (the host and WSL have no zsync):
    MSYS_NO_PATHCONV=1 docker exec -w /tmp <id>-zsync zsync -i /srv/old.bin -o /tmp/out.bin http://127.0.0.1/new.bin.zsync

Clean up: `docker rm -fv <id>-zsync`.

## Smoke results (2026-12-04, P=39820)

| Client | Request | Result |
|---|---|---|
| Git for Windows curl 8.22 | `http://127.0.0.1:39820/new.bin.zsync` | 200 `application/x-zsync`, 3256 bytes |
| Git for Windows curl 8.22 | `-r 0-9,2048-2057 …/new.bin` | 206 `multipart/byteranges` |
| Git for Windows curl 8.22 | `…/abs.bin.zsync` | `URL: http://127.0.0.1:39820/new.bin` |
| zsync 0.6.2 client | `-i /srv/old.bin … new.bin.zsync` | `checksum matches OK`, `used 1036288 local, fetched 13025`; SHA-1 of the output equals `new.bin`; 3 range GETs in the nginx log |
| zsync 0.6.2 client | `… bad.bin.zsync` | exit 2, `Aborting, download available in out2.bin.part`; no `out2.bin` written |

Limits: HTTP only (no TLS). The zsync client was run inside the container, so `abs.bin.zsync` (host port in the URL)
was checked for content only. Compressed (`.gz`, `-z`) zsync files are not provided. For the port, an acceptance
check is: output SHA-1 equals `SHA1SUMS`, far fewer than 1 MiB fetched (nginx access log), and with `bad.bin.zsync`
a non-zero exit and no final file.
