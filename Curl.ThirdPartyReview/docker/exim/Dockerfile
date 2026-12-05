FROM debian:trixie-slim@sha256:8aa5a7bf5a1955bddbe7d74fcdd0b91ab30e74362a8b73af672b0481b35b44a0
RUN apt-get update && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends \
      exim4-daemon-heavy=4.98.2-1+deb13u6 openssl \
 && rm -rf /var/lib/apt/lists/*
# Debian's exim reads /etc/exim4/exim4.conf before its generated config.
COPY exim4.conf /etc/exim4/exim4.conf
COPY passwd /etc/exim4/passwd
COPY entrypoint.sh /entrypoint.sh
RUN chmod +x /entrypoint.sh && chmod 644 /etc/exim4/exim4.conf /etc/exim4/passwd
EXPOSE 25 465 587
ENTRYPOINT ["/entrypoint.sh"]
