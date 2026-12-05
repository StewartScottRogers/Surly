# curlreview/proftpd:1 = instantlinux/proftpd:1.3.9e-r1 + mod_tls (explicit and implicit FTPS) + an SFTP virtual host.
# The upstream image ships only mod_sftp, so FTPS needs the Alpine proftpd-mod_tls package of the same version.
FROM instantlinux/proftpd:1.3.9e-r1
RUN apk add --no-cache proftpd-mod_tls=1.3.9e-r1 openssl \
 && mkdir -p /run/secrets /etc/proftpd/tls
COPY tls.conf vhosts.conf /etc/proftpd/conf.d/
COPY start.sh /usr/local/bin/start.sh
RUN chmod 755 /usr/local/bin/start.sh
EXPOSE 21 990 2222
ENTRYPOINT ["/usr/local/bin/start.sh"]
