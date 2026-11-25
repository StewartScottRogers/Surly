#!/bin/bash
# Runs inside a throwaway client container on the same docker network as ipa.test.local.
export KRB5_CONFIG=/cfg/krb5.conf KRB5CCNAME=FILE:/tmp/cc
echo ADMINpassword123 | kinit admin >/dev/null && klist | sed -n 2p
curl --version | head -1; curl --version | grep -o 'GSS-API\|SPNEGO\|Kerberos' | tr '\n' ' '; echo
echo "== SPNEGO login_kerberos"
curl -sS -k --negotiate -u : -o /dev/null -w 'http=%{http_code}\n' -D /tmp/h.txt https://ipa.test.local/ipa/session/login_kerberos -H 'Referer: https://ipa.test.local/ipa'
grep -i -E '^set-cookie: ipa_session' /tmp/h.txt | cut -c1-40
echo "== without ticket"
kdestroy; curl -sS -k --negotiate -u : -o /dev/null -w 'http=%{http_code}\n' https://ipa.test.local/ipa/session/login_kerberos
echo ADMINpassword123 | kinit admin >/dev/null
echo "== LDAP SASL GSSAPI"
command -v ldapwhoami && ldapwhoami -N -Y GSSAPI -H ldap://ipa.test.local 2>&1 | tail -1
