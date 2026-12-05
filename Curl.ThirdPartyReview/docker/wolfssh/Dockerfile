# curlreview/wolfssh:1 = wolfSSH 1.6.0 wolfsshd (GPLv3) on wolfSSL 5.9.4, both built from source.
# A fifth SSH stack (after OpenSSH, SFTPGo, asyncssh, Erlang/OTP ssh), with SFTP and SCP.
FROM debian:trixie-slim AS build
RUN apt-get update && apt-get install -y --no-install-recommends \
      build-essential autoconf automake libtool ca-certificates wget libcrypt-dev \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /build
RUN wget -q https://github.com/wolfSSL/wolfssl/archive/refs/tags/v5.9.4-stable.tar.gz -O wolfssl.tgz \
 && wget -q https://github.com/wolfSSL/wolfssh/archive/refs/tags/v1.6.0-stable.tar.gz -O wolfssh.tgz \
 && tar xzf wolfssl.tgz && tar xzf wolfssh.tgz
RUN cd wolfssl-5.9.4-stable && ./autogen.sh >/dev/null \
 && ./configure --enable-ssh --enable-keygen --enable-curve25519 --enable-ed25519 --prefix=/usr/local >/dev/null \
 && make -j"$(nproc)" >/dev/null && make install >/dev/null && ldconfig
RUN cd wolfssh-1.6.0-stable && ./autogen.sh >/dev/null \
 && ./configure --enable-sshd --enable-sftp --enable-scp --enable-shell --prefix=/usr/local >/dev/null \
 && make -j"$(nproc)" >/dev/null && make install >/dev/null

FROM debian:trixie-slim
RUN apt-get update && apt-get install -y --no-install-recommends openssl \
 && rm -rf /var/lib/apt/lists/*
COPY --from=build /usr/local/lib/ /usr/local/lib/
COPY --from=build /usr/local/bin/ /usr/local/bin/
COPY --from=build /build/wolfssh-1.6.0-stable/apps/wolfsshd/.libs/wolfsshd /usr/local/sbin/wolfsshd
RUN ldconfig && mkdir -p /etc/wolfsshd
COPY sshd_config /etc/wolfsshd/sshd_config
COPY start.sh /usr/local/bin/start.sh
RUN chmod 755 /usr/local/bin/start.sh
EXPOSE 22
ENTRYPOINT ["/usr/local/bin/start.sh"]
