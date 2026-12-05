# curlreview/wolfssh:1

wolfSSH **1.6.0** `wolfsshd` on wolfSSL **5.9.4**, both built from the GitHub release tarballs on `debian:trixie-slim`
(`debian@sha256:8aa5a7bf5a1955bddbe7d74fcdd0b91ab30e74362a8b73af672b0481b35b44a0` when built): a fifth SSH stack
(after OpenSSH, SFTPGo, asyncssh, Erlang/OTP ssh), aimed at embedded devices. GPLv3.

`start.sh` creates the login user (`SSH_USER` / `SSH_PASS`, default `test` / `secret`, test values) with
`~/hello.txt` ("hello from wolfsshd") and an ECDSA P-256 host key at every start. `sshd_config` allows password
logins and the built-in SFTP subsystem.

## Build and run

    docker build -t curlreview/wolfssh:1 docker/wolfssh
    docker run -d --name <id>-wolfssh -p 127.0.0.1:<P>:22 curlreview/wolfssh:1

Clean up with `docker rm -fv <id>-wolfssh`.

Build fix (2026-12-04): the runtime stage now copies `apps/wolfsshd/.libs/wolfsshd`. The earlier build copied the
libtool wrapper script `apps/wolfsshd/wolfsshd`, and the container exited at once ("'/usr/local/sbin/.libs/wolfsshd'
does not exist").

## Smoke results (2026-12-04, port 39320)

| Client | Command | Result |
|---|---|---|
| WSL curl 8.18 | `curl -k sftp://127.0.0.1:39320/~/hello.txt -u test:secret` | `hello from wolfsshd`, exit 0 |
| WSL curl 8.18 | same with `-u test:wrong` | `(67) Authentication failure` |
| WSL curl 8.18 | `sftp://…/~/` | long listing (owner column `?`, numeric uid/gid), exit 0 |
| WSL curl 8.18 | `-T u.txt sftp://…/home/test/up2.txt` | exit 0 |
| WSL curl 8.18 | `scp://…/~/hello.txt` / `scp://…/home/test/hello.txt` / `-T` to SCP | `(78) Unexpected channel close` / 78 / `(25)`; server log "Failed to finish SCP operation" |
| Git for Windows curl 8.22 | any `sftp://` or `scp://` | `(2) Failure establishing ssh session: -5, Unable to exchange encryption keys` |

## Limits

- **SFTP only, from WSL only.** Git for Windows curl's libssh2 (WinCNG) finds no common key exchange with wolfSSH
  (ECDSA host key, ECDH/curve25519 exchanges); not worked around.
- SCP fails with libssh2 (both download and upload); do not use this server for SCP comparisons.
- The log line "Subsystem is recognized but not implemented" at start is harmless: SFTP works.
- Listings show `?` as the link count and numeric owner/group.
