# curlreview/krb5-kdc:1

MIT Kerberos KDC + kadmind (Debian bookworm), realm `TEST.LOCAL`, created on first start by `entrypoint.sh`.
Ports: 88 tcp+udp (KDC), 749 (kadmin). AES enctypes only.

Principals: `test@TEST.LOCAL` / `test` (env `USER_PRINC`/`USER_PASS`), `admin/admin` / `admin`, and service principals
from env `SERVICE_PRINCS` (space separated, default `HTTP/web.test.local`), whose keys go to `/keytabs/service.keytab`
(`docker cp <ctr>:/keytabs/service.keytab .` to give a test server its keytab).

`krb5.conf` in this folder is the client config: KDC host name `kdc`, so give the container `--network-alias kdc`
(or map `kdc` to 127.0.0.1 and use the published port on the host).

Build: `docker build -t curlreview/krb5-kdc:1 .`

Run: `docker run -d --name kdc --hostname kdc --network <net> --network-alias kdc -p 127.0.0.1:<P>:88 -p 127.0.0.1:<P>:88/udp -p 127.0.0.1:<Q>:749 curlreview/krb5-kdc:1`

Smoke (throwaway client on the same network):

    docker run --rm --network <net> -v <this folder>/krb5.conf:/etc/krb5.conf:ro debian:bookworm-slim sh -c \
      'apt-get -qq update; apt-get -qq install -y krb5-user; echo test | kinit test@TEST.LOCAL && klist && kvno HTTP/web.test.local@TEST.LOCAL'
    -> Default principal: test@TEST.LOCAL ... krbtgt/TEST.LOCAL@TEST.LOCAL
    -> HTTP/web.test.local@TEST.LOCAL: kvno = 2
    wrong password -> kinit: Password incorrect while getting initial credentials
