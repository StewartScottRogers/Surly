FROM debian:trixie-slim@sha256:8aa5a7bf5a1955bddbe7d74fcdd0b91ab30e74362a8b73af672b0481b35b44a0
RUN apt-get update && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends \
      cyrus-imapd=3.10.2-1+deb13u2 cyrus-pop3d=3.10.2-1+deb13u2 \
      sasl2-bin=2.1.28+dfsg1-9 libsasl2-modules=2.1.28+dfsg1-9 \
      busybox openssl \
 && rm -rf /var/lib/apt/lists/*
COPY imapd.conf /etc/imapd.conf
COPY cyrus.conf /etc/cyrus.conf
COPY entrypoint.sh /entrypoint.sh
RUN chmod +x /entrypoint.sh
EXPOSE 143 993 110 995
ENTRYPOINT ["/entrypoint.sh"]
