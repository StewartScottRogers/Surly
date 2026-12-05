# curlreview/ech:1 - TLS Encrypted Client Hello (ECH) test server on Fedora 45: OpenSSL 4.0.3 `s_server`, or
# nginx 1.30.7 `ssl_ech_file` (MODE=nginx).
# Keys (CA, server certificate, ECH key pairs) are generated at container start in /ech; none are in the image.
# fedora:45 floats; this digest is the one built and smoke-tested on 2026-12-02.
FROM fedora:45@sha256:a7d72ba2745b100a3351087472e5ee7b2450af7cf331e7673007e3817612839c
RUN dnf -y install --setopt=install_weak_deps=False openssl-4.0.3-1.fc45 nginx-1.30.7-2.fc45 \
 && dnf clean all \
 && openssl ech -help >/dev/null 2>&1
COPY entrypoint.sh /entrypoint.sh
COPY nginx.conf /etc/nginx/ech.conf
RUN chmod +x /entrypoint.sh && mkdir -p /www \
 && echo 'hello from the ECH backend (inner name)' > /www/index.html \
 && echo 'hello from the ECH backend (inner name)' > /www/hello.txt
ENV PUBLIC_NAME=public.test BACKEND_NAME=backend.test
EXPOSE 443
ENTRYPOINT ["/entrypoint.sh"]
