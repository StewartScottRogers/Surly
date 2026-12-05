# freeipa/freeipa-server:almalinux-10-4.13.4

KDC + SPNEGO-protected HTTPS + LDAP with SASL GSSAPI + CA, realm TEST.LOCAL, host ipa.test.local.

```
docker network create <id>-net
docker run -d --name <id>-ipa --hostname ipa.test.local --network <id>-net --network-alias ipa.test.local --privileged \
  --sysctl net.ipv6.conf.all.disable_ipv6=0 -p 127.0.0.1:<https>:443 -v <id>-ipa-data:/data \
  freeipa/freeipa-server:almalinux-10-4.13.4 \
  ipa-server-install -U -r TEST.LOCAL -n test.local -p DMpassword123 -a ADMINpassword123 --no-ntp --no-host-dns
```

Wait for `FreeIPA server configured.` in `docker logs` (about 7 minutes on Docker Desktop). Remove the `<id>-ipa-data`
volume afterwards.

Client: a throwaway container of the same image (curl 8.12.1 with GSS-API/SPNEGO, kinit, ldapwhoami) on the network:

```
docker run --rm --network <id>-net -v <this dir>:/cfg:ro --entrypoint bash freeipa/freeipa-server:almalinux-10-4.13.4 /cfg/client-smoke.sh
```

Expected: `Default principal: admin@TEST.LOCAL`; SPNEGO `http=200` plus an `ipa_session` cookie; without a ticket
`http=401`; `dn: uid=admin,cn=users,cn=accounts,dc=test,dc=local` from `ldapwhoami -N -Y GSSAPI`. `-N` is needed because
reverse DNS of the container IP returns the docker network name. That curl build has no ldap://, and C curl's LDAP
cannot do SASL binds anyway. To test a Debian/WSL curl, install krb5-user and use `krb5.conf` from this folder.
