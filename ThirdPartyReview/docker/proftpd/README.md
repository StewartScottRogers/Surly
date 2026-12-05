# curlreview/proftpd:1

ProFTPD **1.3.9e** from 🟢 `instantlinux/proftpd:1.3.9e-r1`
(`instantlinux/proftpd@sha256:4db4eed5704308c0bee26e81aac5680b657290557a4e48a14f1fe411c2571bb2`) plus the Alpine
`proftpd-mod_tls=1.3.9e-r1` package: one container with plain FTP, **explicit FTPS** (AUTH TLS, optional), **implicit
FTPS**, **MLSD/MLST** and **SFTP** (mod_sftp, a non-OpenSSH SSH stack). The upstream image ships only mod_sftp, so the
build adds mod_tls.

`start.sh` makes, at every start, a throw-away self-signed certificate (`CN=localhost`, SAN `localhost`, `127.0.0.1`),
the SSH host keys (RSA 2048, ECDSA P-256) and the user `ftpuser` (password from `FTPUSER_PASS`, default `secret`, test
value) with `~/hello.txt` ("hello from proftpd") and `~/sub/`. Nothing secret is in the image or the repo.

| Container port | What |
|---|---|
| 21 | FTP; AUTH TLS offered, not required (`tls.conf`) |
| 990 | implicit FTPS (`vhosts.conf`, `TLSRequired on`) |
| 2222 | SFTP (mod_sftp, password auth; no SCP) |
| `PASV_MIN_PORT`-`PASV_MAX_PORT` | passive data ports; publish them with the **same numbers** outside (EPSV gives only the port) |

## Build and run

    docker build -t curlreview/proftpd:1 docker/proftpd
    docker run -d --name <id>-proftpd -e FTPUSER_PASS=secret -e PASV_MIN_PORT=<D1> -e PASV_MAX_PORT=<D8> \
      -p 127.0.0.1:<P>:21 -p 127.0.0.1:<D1>-<D8>:<D1>-<D8> -p 127.0.0.1:<P990>:990 -p 127.0.0.1:<P2222>:2222 \
      curlreview/proftpd:1

Ready in ~3 s ("standalone mode STARTUP"). Clean up with `docker rm -fv <id>-proftpd`.

## Smoke results (2026-12-04, Git for Windows curl 8.22; ports 39260, 39261-39268, 39270, 39271)

| Command | Result |
|---|---|
| `curl ftp://127.0.0.1:39260/hello.txt -u ftpuser:secret` | `hello from proftpd`, exit 0 |
| same with `-u ftpuser:wrong` | `(67) Access denied: 530` |
| `curl ftp://127.0.0.1:39260/ -u ftpuser:secret -X MLSD` | MLSD facts (`modify=…;perm=…;size=19;type=file;unique=…;UNIX.mode=0644;…; hello.txt`) |
| `curl --ssl-reqd -k --ssl-no-revoke ftp://127.0.0.1:39260/hello.txt -u …` (explicit FTPS) | file, exit 0 |
| `curl -k --ssl-no-revoke ftps://127.0.0.1:39270/hello.txt -u …` (implicit FTPS) | file, exit 0 |
| `curl --ssl-reqd -k --ssl-no-revoke -T u.txt ftp://127.0.0.1:39260/sub/u.txt -u …`, then `-l` on `/sub/` | exit 0, `u.txt` listed |
| `curl -k sftp://127.0.0.1:39271/~/hello.txt -u ftpuser:secret` | file, exit 0 |
| same with `-u ftpuser:wrong` | `(67) Authentication failure` |

## Limits and gotchas

- `TLSRequired off` on port 21: plain and explicit FTPS share it. For a "TLS required" negative check use port 990
  without TLS, or change `tls.conf`.
- Schannel needs `--ssl-no-revoke` (self-signed, no CRL); use `localhost` or `-k`.
- mod_sftp gives SFTP only here; SCP was not tested.
- The upstream entrypoint would create the home as a literal `~ftpuser` folder; `start.sh` creates the user first.
