# alpine/openssl 3.5.9 as legacy-TLS / OCSP-stapling / OCSP-responder test server. Keys are made at start (start.sh).
FROM alpine/openssl:3.5.9@sha256:b5d60ce9b9a318fa4efda9b0cd2111fa1e536342072885e8e2ce37c40f653ed9
COPY start.sh /start.sh
RUN chmod 755 /start.sh
EXPOSE 4410 4411 4412 4413 4414 2560
ENTRYPOINT ["/bin/sh", "/start.sh"]
