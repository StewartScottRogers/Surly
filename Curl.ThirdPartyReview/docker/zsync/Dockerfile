# curlreview/zsync:1 - zsync 0.6.2 (Debian 0.6.2-8: zsyncmake + zsync client) behind nginx 1.26 (HTTP/1.1 ranges,
# multipart/byteranges). netbase gives zsync /etc/services (else "http://host/" URLs without a port fail). For the port's --zsync / --zsync-seed options (delta download by a zsync 0.6 control file).
FROM debian:trixie-slim
RUN apt-get update && apt-get install -y --no-install-recommends zsync=0.6.2-8 nginx-light netbase ca-certificates \
 && rm -rf /var/lib/apt/lists/* && rm -f /etc/nginx/sites-enabled/default
COPY nginx.conf /etc/nginx/conf.d/zsync.conf
COPY entrypoint.sh /entrypoint.sh
EXPOSE 80
ENTRYPOINT ["/bin/sh", "/entrypoint.sh"]
