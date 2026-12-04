# fclairamb/ftpserver 0.16.9

Pulled image (🟢, `fclairamb/ftpserver@sha256:2f03de01df1cc08401860e0eae3f0b4a9551ce45593ecb389161623b7aa37608`):
a Go FTP server (ftpserverlib), a fourth FTP stack next to vsftpd, ProFTPD and pyftpdlib. MLSD/MLST, explicit FTPS
(AUTH TLS) and, as a second instance, **implicit FTPS**; `HASH`/`XSHA256`-style extensions switched on.

Two configs, one container each:

| File | Mode | Listen | Passive range (as committed) |
|---|---|---|---|
| `ftpserver.json` | `ClearOrEncrypted` (plain or AUTH TLS) | 2121 | 2122-2130 |
| `ftpserver-implicit.json` | `ImplicitEncryption` | 2131 | 2132-2140 |

Users (test values): `test` / `secret` (read-write), `ro` / `secret` (read-only); both rooted at `/tmp` in the
container (starts empty).

The passive ports must be published with the **same numbers** outside (EPSV returns only the port), and agents may
publish only their own range. So copy the JSON to the scratchpad and move the listen and passive ports into your
range before running. TLS: the configs read `/app/cert.pem` and `/app/key.pem`; generate them at run time (never in
the repo; `docker/.gitignore` ignores `*.pem`).

## Run

    openssl req -x509 -newkey rsa:2048 -nodes -days 30 -subj /CN=localhost \
      -addext "subjectAltName=DNS:localhost,IP:127.0.0.1" -keyout key.pem -out cert.pem
    sed -e 's/:2121/:<P>/; s/"start": 2122, "end": 2130/"start": <P+1>, "end": <P+8>/' docker/ftpserver/ftpserver.json > ftpserver.json
    MSYS_NO_PATHCONV=1 docker run -d --name <id>-ftpserver -v "<dir>/cert.pem:/app/cert.pem:ro" \
      -v "<dir>/key.pem:/app/key.pem:ro" -v "<dir>/ftpserver.json:/app/ftpserver.json:ro" \
      -p 127.0.0.1:<P>-<P+8>:<P>-<P+8> fclairamb/ftpserver:0.16.9 -conf /app/ftpserver.json

Same for `ftpserver-implicit.json` (`:2131`, `2132-2140`) in a second container. Ready in ~1 s. Clean up with
`docker rm -fv <id>-ftpserver <id>-ftpserver-imp`.

## Smoke results (2026-12-04; explicit on 39280 + 39281-39288, implicit on 39290 + 39291-39298)

| Client | Command | Result |
|---|---|---|
| Git for Windows curl 8.22 | `curl -T u.txt ftp://127.0.0.1:39280/u.txt -u test:secret`, then GET | exit 0, content back |
| Git for Windows curl 8.22 | `-u test:wrong` | `(67) Access denied: 530` |
| Git for Windows curl 8.22 | `-X MLSD` on `/` | `Type=file;Size=3;Modify=20261204225906; u.txt` |
| Git for Windows curl 8.22 | `--ssl-reqd -k --ssl-no-revoke ftp://…:39280/u.txt` | exit 0 |
| Git for Windows curl 8.22 | `-T u.txt ftp://…:39280/ro.txt -u ro:secret` | `(25) Failed FTP upload: 550` |
| Git for Windows curl 8.22 | `-k --ssl-no-revoke -T u.txt ftps://127.0.0.1:39290/u.txt`, then GET | exit 0, content back |
| Git for Windows curl 8.22 | `ftp://127.0.0.1:39290/u.txt --max-time 5` (plain to implicit port) | `(28)` timeout |
| WSL curl 8.18 | `-k ftps://…:39290/u.txt` ; `--ssl-reqd -k ftp://…:39280/u.txt` | exit 0, exit 0 |

## Limits and gotchas

- MLSD facts are capitalised (`Type=`, `Size=`, `Modify=`) and only three are sent, unlike ProFTPD's long list.
- `-Q HASH` (no argument) answers 501 (curl 21). The hash commands need a file argument; C curl has no option that
  uses them, so they are for raw `-Q`/`-X` checks only.
- Each container has its own `/tmp`: files uploaded to one instance are not visible in the other.
- Schannel needs `--ssl-no-revoke` with the self-signed certificate.
