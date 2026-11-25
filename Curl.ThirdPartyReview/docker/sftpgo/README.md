# drakkan/sftpgo:v2.7.6-alpine

Go SSH/SFTP + FTP/FTPS server (not OpenSSH). Users come from `users.json` (SFTPGO_LOADDATA_FROM):

- `alice` / `alice`: password login, all protocols.
- `bob` / `bob`: password and publickey login denied; keyboard-interactive only, through `kbdint.sh`
  (two rounds of one prompt each; both answers must be `bob`).

`cert.pem` / `key.pem`: self-signed localhost cert for FTPS.
Ports: 2022 SFTP, 2121 FTP (explicit TLS allowed), 990 implicit FTPS, passive range set by env.

```
docker run -d --name <id>-sftpgo -p 127.0.0.1:<sftp>:2022 -p 127.0.0.1:<ftp>:2121 -p 127.0.0.1:<ftps>:990 \
  -p 127.0.0.1:<pasv0>-<pasv9>:<pasv0>-<pasv9> -v <this dir>:/cfg:ro \
  -e SFTPGO_LOADDATA_FROM=/cfg/users.json \
  -e SFTPGO_SFTPD__KEYBOARD_INTERACTIVE_AUTHENTICATION=true -e SFTPGO_SFTPD__KEYBOARD_INTERACTIVE_AUTH_HOOK=/cfg/kbdint.sh \
  -e SFTPGO_FTPD__BINDINGS__0__PORT=2121 -e SFTPGO_FTPD__BINDINGS__0__TLS_MODE=0 -e SFTPGO_FTPD__BINDINGS__0__FORCE_PASSIVE_IP=127.0.0.1 \
  -e SFTPGO_FTPD__BINDINGS__1__PORT=990 -e SFTPGO_FTPD__BINDINGS__1__TLS_MODE=2 -e SFTPGO_FTPD__BINDINGS__1__FORCE_PASSIVE_IP=127.0.0.1 \
  -e SFTPGO_FTPD__PASSIVE_PORT_RANGE__START=<pasv0> -e SFTPGO_FTPD__PASSIVE_PORT_RANGE__END=<pasv9> \
  -e SFTPGO_FTPD__CERTIFICATE_FILE=/cfg/cert.pem -e SFTPGO_FTPD__CERTIFICATE_KEY_FILE=/cfg/key.pem \
  drakkan/sftpgo:v2.7.6-alpine
```

Smoke:

```
curl -k -u alice:alice -T f.txt sftp://127.0.0.1:<sftp>/up.txt
curl -u alice:alice ftp://127.0.0.1:<ftp>/
curl -k --ssl-reqd -u alice:alice ftp://127.0.0.1:<ftp>/up.txt
curl -k -u alice:alice ftps://127.0.0.1:<ftps>/up.txt
curl -k -u bob:bob sftp://127.0.0.1:<sftp>/          # keyboard-interactive, 2 rounds
```

Notes:
- C curl (libssh2) answers a keyboard-interactive round only when it has exactly one prompt; a single round with two
  prompts receives empty answers. Hence two one-prompt rounds.
- No WinCNG kex script needed: Git for Windows curl negotiates diffie-hellman-group-exchange-sha256. The very first
  connection once failed with libssh2 -8 "Unable to exchange encryption keys"; the next ~40 succeeded.
