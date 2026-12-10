# curlreview/nginx-mldsa:1 - the cached nginx:1.30.8-alpine (built with OpenSSL 3.5.9) plus the openssl CLI
# (Alpine 3.24 openssl 3.5.x) so ML-DSA (FIPS 204) certificate chains are made at every start. For the port's
# --mldsa-verify / --no-mldsa-verify options. No key is in the image.
FROM nginx:1.30.8-alpine
RUN apk add --no-cache openssl
COPY 40-mldsa-certs.sh /docker-entrypoint.d/40-mldsa-certs.sh
COPY mldsa.conf /etc/nginx/conf.d/default.conf
RUN chmod +x /docker-entrypoint.d/40-mldsa-certs.sh
EXPOSE 8443 8444 8445 8446
