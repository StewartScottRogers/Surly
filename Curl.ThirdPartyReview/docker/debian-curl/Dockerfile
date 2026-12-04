# Debian sid's packaged curl as extra reference clients:
#   curl         = Debian's curl binary (libcurl4t64, OpenSSL, HTTP/3 via ngtcp2-crypto-ossl)
#   curl-gnutls  = tiny client (h3get.c) linked to Debian's libcurl4-gnutls (GnuTLS, HTTP/3 via ngtcp2-crypto-gnutls);
#                  Debian ships no curl binary for the GnuTLS flavour.
# sid moves: the build fails if either flavour stops listing HTTP3.
FROM debian:sid-20261123-slim@sha256:221cb1673dc474811ff69c5d40750ad1c7043b45df553072709a58328b6a156e
COPY h3get.c /tmp/h3get.c
RUN apt-get update \
 && apt-get install -y --no-install-recommends curl ca-certificates libcurl4-gnutls-dev gcc libc6-dev \
 && gcc -O2 -o /usr/local/bin/curl-gnutls /tmp/h3get.c -lcurl \
 && apt-get purge -y gcc libc6-dev && apt-get autoremove -y && apt-get install -y --no-install-recommends libcurl4-gnutls \
 && rm -rf /var/lib/apt/lists/* /tmp/h3get.c \
 && curl -V && curl -V | grep -q HTTP3 \
 && curl-gnutls -V && curl-gnutls -V | grep GnuTLS | grep -q ngtcp2 \
 && dpkg-query -W curl libcurl4t64 libcurl4-gnutls libngtcp2-crypto-gnutls8 libngtcp2-crypto-ossl0 libgnutls30t64 libssl3t64 > /versions.txt; cat /versions.txt
ENTRYPOINT ["curl"]
