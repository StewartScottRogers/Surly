# curlreview/vsftpd:1

vsftpd 3.0.3 (Debian bookworm) for FTP and explicit FTPS (AUTH TLS) with `require_ssl_reuse=YES`.
Replaces `fauria/vsftpd` (only a `latest` tag, last pushed 2023-01).

- User `test` / `test`, home `/home/test` (chroot, writable), file `hello.txt` ("hello from vsftpd").
- Self-signed cert, CN=localhost (use `-k`).
- tini is PID 1. Without it, vsftpd as PID 1 exits with code 139 after an FTPS data transfer and the container dies
  (seen on both alpine 3.20 vsftpd 3.0.5 and Debian vsftpd 3.0.3).
- Env: `PASV_MIN`/`PASV_MAX` (must equal the published range, same numbers inside and outside), `PASV_ADDRESS`
  (default 127.0.0.1), `FTPS=off|optional|required` (`required` forces TLS for login and data).
- Protocol log: `/var/log/vsftpd.log` inside the container.

Build: `docker build -t curlreview/vsftpd:1 .`

Run (FTPS required):

    docker run -d --name ftps -p 127.0.0.1:<P>:21 -p 127.0.0.1:<A>-<B>:<A>-<B> -e PASV_MIN=<A> -e PASV_MAX=<B> -e FTPS=required curlreview/vsftpd:1

Plain FTP: same with `-e FTPS=off`.

Smoke:

    curl --ssl-reqd -k -u test:test ftp://127.0.0.1:<P>/hello.txt          -> hello from vsftpd
    curl --ssl-reqd -k -u test:test -T f ftp://127.0.0.1:<P>/f             -> exit 0
    curl --no-sessionid --ssl-reqd -k -u test:test ftp://127.0.0.1:<P>/hello.txt -> exit 18 (reuse enforced)
