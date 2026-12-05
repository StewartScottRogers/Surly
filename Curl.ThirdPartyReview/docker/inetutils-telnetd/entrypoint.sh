#!/bin/sh
# inetutils telnetd has no standalone mode; inetutils-inetd (foreground, -d) starts it per connection.
# Debian's CVE-2026-24061 fix drops every NEW-ENVIRON variable unless it is named with --accept-env;
# ACCEPT_ENV (space separated) lists the accepted names. inetd.conf cannot quote, so the telnetd command
# line lives in a wrapper script.
: "${MODE:=showenv}" "${ACCEPT_ENV:=USER FOO LANG DISPLAY}"
ACC=""
for v in $ACCEPT_ENV; do ACC="$ACC --accept-env=$v"; done
if [ "$MODE" = "login" ]; then
  printf '#!/bin/sh\nexec /usr/sbin/telnetd%s\n' "$ACC" > /usr/local/bin/telnetd-wrap
else
  printf '#!/bin/sh\nexec /usr/sbin/telnetd%s -E "/usr/local/bin/showenv.sh %%U"\n' "$ACC" > /usr/local/bin/telnetd-wrap
fi
chmod +x /usr/local/bin/telnetd-wrap
echo 'telnet stream tcp nowait root /usr/local/bin/telnetd-wrap telnetd-wrap' > /etc/inetd.conf
exec /usr/sbin/inetutils-inetd -d /etc/inetd.conf
