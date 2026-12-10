# nghttp2 1.71.0 servers (Debian sid: nghttp2-server = nghttpd, nghttp2-proxy = nghttpx) with odd HTTP/2 settings. See README.md.
FROM debian:sid-20261123-slim@sha256:221cb1673dc474811ff69c5d40750ad1c7043b45df553072709a58328b6a156e
RUN apt-get update \
 && apt-get install -y --no-install-recommends nghttp2-server nghttp2-proxy openssl \
 && rm -rf /var/lib/apt/lists/* \
 && dpkg-query -W nghttp2-server nghttp2-proxy libnghttp2-14 \
 && nghttpd --version | grep -q 'nghttp2/1.71.0' && nghttpx --version | grep -q 'nghttp2/1.71.0'
COPY start.sh /start.sh
RUN chmod 755 /start.sh
EXPOSE 8441 8442 8443 8444 8445
ENTRYPOINT ["/bin/sh", "/start.sh"]
