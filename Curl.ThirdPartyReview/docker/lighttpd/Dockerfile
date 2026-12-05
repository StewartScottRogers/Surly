# curlreview/lighttpd:1 - lighttpd 1.4.85 built from the release tarball on Alpine 3.24.4, for HTTP Digest
# SHA-256 / SHA-512-256 / userhash, brotli + zstd + gzip responses, HTTP/2 (h2 over TLS, h2c), and optional or
# required TLS client certificates.
# Why a source build: Alpine's lighttpd 1.4.85-r0 uses OpenSSL for digests, and OpenSSL headers do not define
# SHA512_256_DIGEST_LENGTH, so "algorithm" => "SHA-512-256" is rejected at start. Building with Nettle makes
# lighttpd's digest code (sys-crypto-md.h) use Nettle, which has SHA-512/256. TLS still uses OpenSSL.
FROM alpine:3.24.4 AS build
ARG LIGHTTPD_VERSION=1.4.85
ARG LIGHTTPD_SHA512=b5fb0039d0f3a54eda55229f762868db4a5941532448036a83a12de3065f6fcbe04f57f8be030a25ad6a82cabc014474449ebb01f0a23d08c23bb729737783a9
RUN apk add --no-cache build-base=0.5-r4 meson=1.11.1-r0 nettle-dev=3.10.2-r0 openssl-dev=3.5.10-r0 \
      brotli-dev=1.2.1-r0 zstd-dev=1.6.0-r1 pcre2-dev=10.49-r0 zlib-dev=1.4-r0 xz \
 && wget -q https://download.lighttpd.net/lighttpd/releases-1.4.x/lighttpd-${LIGHTTPD_VERSION}.tar.xz \
 && echo "${LIGHTTPD_SHA512}  lighttpd-${LIGHTTPD_VERSION}.tar.xz" | sha512sum -c - \
 && tar xf lighttpd-${LIGHTTPD_VERSION}.tar.xz \
 && cd lighttpd-${LIGHTTPD_VERSION} \
 && meson setup build --prefix=/usr/local --buildtype=release \
      -Dwith_nettle=true -Dwith_openssl=true -Dwith_brotli=enabled -Dwith_zstd=enabled -Dwith_zlib=enabled -Dwith_pcre2=true \
 && ninja -C build && DESTDIR=/out ninja -C build install

FROM alpine:3.24.4
RUN apk add --no-cache nettle=3.10.2-r0 openssl=3.5.10-r0 brotli-libs=1.2.1-r0 zstd-libs=1.6.0-r1 pcre2=10.49-r0 zlib=1.4-r0
COPY --from=build /out/usr/local/ /usr/local/
COPY lighttpd.conf /etc/lighttpd/lighttpd.conf
COPY entrypoint.sh /entrypoint.sh
# Test-only credentials (not secrets): user / Pass-2026 in every realm.
# users.plain: plain backend, lighttpd computes MD5, SHA-256 and SHA-512-256 itself.
# users.htdigest: htdigest backend for the userhash realm: user:realm:H(user:realm:pw):H(user:realm), one line per hash.
RUN mkdir -p /etc/lighttpd && printf 'user:Pass-2026\n' > /etc/lighttpd/users.plain \
 && u=user r=userhash p=Pass-2026 \
 && md5=$(printf '%s' "$u:$r:$p" | md5sum | cut -d' ' -f1) \
 && md5u=$(printf '%s' "$u:$r" | md5sum | cut -d' ' -f1) \
 && s256=$(printf '%s' "$u:$r:$p" | sha256sum | cut -d' ' -f1) \
 && s256u=$(printf '%s' "$u:$r" | sha256sum | cut -d' ' -f1) \
 && printf '%s:%s:%s:%s\n%s:%s:%s:%s\n' "$u" "$r" "$md5" "$md5u" "$u" "$r" "$s256" "$s256u" > /etc/lighttpd/users.htdigest \
 && mkdir -p /var/www/html/basic /var/www/html/digest /var/www/html/sha256 /var/www/html/sha512-256 \
      /var/www/html/userhash /var/www/html/mtls \
 && for d in basic digest sha256 sha512-256 userhash mtls; do echo "hello from lighttpd /$d" > /var/www/html/$d/hello.txt; done \
 && echo 'hello from lighttpd (anonymous)' > /var/www/html/hello.txt \
 && awk 'BEGIN{for(i=0;i<2000;i++) print "compressible line " i " lorem ipsum dolor sit amet"}' > /var/www/html/big.txt \
 && chmod +x /entrypoint.sh
EXPOSE 80 443 8443
ENTRYPOINT ["/entrypoint.sh"]
