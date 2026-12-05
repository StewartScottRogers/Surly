#!/bin/sh
# Creates the realm on first start. Env: MASTER_PASS, USER_PRINC/USER_PASS, SERVICE_PRINCS (space separated,
# e.g. "HTTP/web.test.local ftp/ftp.test.local"); their keys go to /keytabs/service.keytab.
set -e
: "${MASTER_PASS:=masterpass}" "${USER_PRINC:=test}" "${USER_PASS:=test}" "${SERVICE_PRINCS:=HTTP/web.test.local}"
if [ ! -f /var/lib/krb5kdc/principal ]; then
  kdb5_util create -s -r TEST.LOCAL -P "$MASTER_PASS"
  kadmin.local -q "addprinc -pw $USER_PASS $USER_PRINC"
  kadmin.local -q "addprinc -pw admin admin/admin"
  mkdir -p /keytabs
  for p in $SERVICE_PRINCS; do
    kadmin.local -q "addprinc -randkey $p"
    kadmin.local -q "ktadd -k /keytabs/service.keytab $p"
  done
  chmod 644 /keytabs/service.keytab
fi
kadmind -nofork &
exec krb5kdc -n
