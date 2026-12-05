#!/bin/sh
# gssftpd runs per connection from inetutils-inetd. FTPD_OPTS (default "-a -l -d"): -a = require GSSAPI
# authentication and authorization (no plain USER/PASS), -A = require authentication only, none = also allow
# USER/PASS (test / test). Passive data ports come from the kernel's ephemeral range: start the container with
# --sysctl net.ipv4.ip_local_port_range="<lo> <hi>" and publish that range so host clients can reach them.
set -e
: "${FTPD_OPTS:=-a -l -d}"
if [ ! -s /etc/krb5.keytab ]; then echo "warning: /etc/krb5.keytab missing (copy ftp/* keys in)" >&2; fi
echo "ftp stream tcp nowait root /usr/local/sbin/gssftpd gssftpd $FTPD_OPTS" > /etc/inetd.conf
exec /usr/sbin/inetutils-inetd -d /etc/inetd.conf
