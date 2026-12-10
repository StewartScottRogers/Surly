FROM debian:bookworm-slim
RUN apt-get update && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends \
      krb5-kdc krb5-admin-server \
 && rm -rf /var/lib/apt/lists/*
COPY krb5.conf /etc/krb5.conf
COPY kdc.conf /etc/krb5kdc/kdc.conf
COPY entrypoint.sh /entrypoint.sh
RUN chmod +x /entrypoint.sh && echo '*/admin@TEST.LOCAL *' > /etc/krb5kdc/kadm5.acl
EXPOSE 88 88/udp 749
VOLUME /keytabs
ENTRYPOINT ["/entrypoint.sh"]
