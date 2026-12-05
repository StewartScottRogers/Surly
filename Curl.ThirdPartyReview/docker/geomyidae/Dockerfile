# geomyidae v0.99 (commit a50f344d50d28b2f60634b71ec5a68512a96baaa) with libtls from LibreSSL (libretls on Alpine).
FROM alpine:3.20.9@sha256:a4f4213abb84c497377b8544c81b3564f313746700372ec4fe84653e4fb03805 AS build
RUN apk add --no-cache git build-base libretls-dev \
 && git clone git://bitreich.org/geomyidae /src \
 && cd /src && git checkout a50f344d50d28b2f60634b71ec5a68512a96baaa \
 && test "$(git rev-parse HEAD)" = a50f344d50d28b2f60634b71ec5a68512a96baaa \
 && make && install -m 755 geomyidae /usr/local/bin/geomyidae

FROM alpine:3.20.9@sha256:a4f4213abb84c497377b8544c81b3564f313746700372ec4fe84653e4fb03805
RUN apk add --no-cache libretls openssl \
 && adduser -D -H -s /sbin/nologin gopher
COPY --from=build /usr/local/bin/geomyidae /usr/local/bin/geomyidae
COPY gopher/ /srv/gopher/
COPY entrypoint.sh /entrypoint.sh
RUN chmod +x /entrypoint.sh /srv/gopher/env.cgi
EXPOSE 70
# One port serves plain gopher and TLS (geomyidae peeks at the first byte). Cert is self-signed, made at start.
ENTRYPOINT ["/entrypoint.sh"]
