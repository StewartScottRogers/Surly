# curlreview/gssftpd:1

MIT krb5-appl 1.0.3 `ftpd` ("gssftpd", FTP server version 5.60) built from source with OpenMandriva's patches
(`OpenMandrivaAssociation/krb5-appl` @ `6cea45a49a35f43f4b0fec4292880531bbf64d93`; tarball sha256-checked),
against Debian trixie MIT krb5 1.21.3. RFC 2228: AUTH GSSAPI, ADAT, PBSZ, PROT C/S/P, CCC. Started per connection by
`inetutils-inetd`. Uses `curlreview/krb5-kdc:1` (realm `TEST.LOCAL`) as the KDC. Not built: PAM (patch 160 needs
configure regenerated, which autoconf 2.72 cannot do for this tree) and the man-page patch (161).

Local user `test` / `test` (`~/hello.txt` = "hello from gssftpd", `~/upload/`). `test@TEST.LOCAL` maps to `test`.
Env `FTPD_OPTS` (default `-a -l -d`): `-a` requires GSSAPI authentication *and* authorization (plain USER is
refused with 530), `-A` authentication only, `-l -d` (no `-a`) also allows USER/PASS.
The image also contains the matching client, `gssftp`.

Build: `docker build -t curlreview/gssftpd:1 .` (downloads from file-store.openmandriva.org and raw.githubusercontent.com)

Run (keytab comes from the KDC at run time, never committed):

    docker network create <id>-krb
    docker run -d --name <id>-kdc --hostname kdc --network <id>-krb --network-alias kdc \
      -e SERVICE_PRINCS="ftp/127.0.0.1 ftp/gssftpd.test.local" -p 127.0.0.1:<K>:88 -p 127.0.0.1:<K>:88/udp curlreview/krb5-kdc:1
    docker cp <id>-kdc:/keytabs/service.keytab <scratch>/service.keytab
    docker create --name <id>-gssftpd --hostname gssftpd.test.local --network <id>-krb --network-alias gssftpd.test.local \
      --sysctl net.ipv4.ip_local_port_range="<lo> <hi>" -p 127.0.0.1:<P>:21 -p 127.0.0.1:<lo>-<hi>:<lo>-<hi> curlreview/gssftpd:1
    docker cp <scratch>/service.keytab <id>-gssftpd:/etc/krb5.keytab && docker start <id>-gssftpd

  The `ip_local_port_range` sysctl makes the passive data ports land in the published range (no PASV range option).
  `krb5.conf` sets `ignore_acceptor_hostname = true`, so a client on the host can use `ftp/127.0.0.1`.

Ticket for a client: `kinit` in a throwaway container writing a FILE ccache to a mounted scratch folder
(`KRB5_CONFIG=<krb5.conf with kdc = kdc> KRB5CCNAME=FILE:/out/ccache kinit test@TEST.LOCAL`, password `test`). On the
host/WSL use the same ccache with a krb5.conf whose `kdc = 127.0.0.1:<K>` and `dns_canonicalize_hostname = false`.

Smoke (2026-12-02):

    gssftp (own client, container on <id>-krb, KRB5CCNAME set):
      printf 'protect private\nget hello.txt\nprotect safe\nls\nprotect clear\nput /etc/hostname upload/h.txt\nquit\n' |
        gssftp -v gssftpd.test.local
      -> 334 ADAT must follow, GSSAPI authentication succeeded, 232 GSSAPI user test@TEST.LOCAL is authorized as test,
         PROT P/S/C each 200, get/ls/put 226; hello.txt = "hello from gssftpd"
    FTPD_OPTS="-l -d": curl -sS -u test:test ftp://127.0.0.1:<P>/hello.txt (both reference curls) -> hello from gssftpd
    wsl curl --krb private -u test: ftp://127.0.0.1:<P>/hello.txt
      -> "Warning: --krb is deprecated and has no function anymore", USER test, 530, (67)

Limits:
- **No reference curl can do `--krb` any more**: curl 8.17 removed FTP Kerberos (RFC 2228) support; both WSL
  curl 8.18 and Git for Windows curl 8.22 print the warning above and send a plain USER. The server is verified only
  with its own `gssftp` client. Use it to check the port's `--krb` against RFC 2228 and gssftp, not against C curl.
- Only `PROT`/`PBSZ` levels clear/safe/private are tested; `CCC` needs `-c` in `FTPD_OPTS`.
- Logging (`-l -d`) goes to syslog, which the image does not run; add a syslogd if server-side logs are needed.
