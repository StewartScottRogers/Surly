# curlreview/curl-fedora:1 - Fedora 45's own curl (libcurl 8.21.0, OpenSSL 4.0.3, ngtcp2/nghttp3) as an HTTP/3
# reference client. A client container: run it on the server's Docker network, or reach host ports through
# host.docker.internal.
# fedora:45 is a floating tag; the digest below is the one built and smoke-tested on 2026-12-02.
FROM fedora:45@sha256:a7d72ba2745b100a3351087472e5ee7b2450af7cf331e7673007e3817612839c
RUN dnf -y install --setopt=install_weak_deps=False curl-8.21.0-9.fc45 libcurl-8.21.0-9.fc45 openssl-4.0.3-1.fc45 \
 && dnf clean all \
 && curl -V | grep -q HTTP3
ENTRYPOINT ["curl"]
CMD ["-V"]
