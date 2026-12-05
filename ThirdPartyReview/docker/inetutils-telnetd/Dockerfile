FROM debian:trixie-slim@sha256:8aa5a7bf5a1955bddbe7d74fcdd0b91ab30e74362a8b73af672b0481b35b44a0
RUN apt-get update && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends \
      inetutils-telnetd=2:2.6-3+deb13u3 inetutils-inetd=2:2.6-3+deb13u3 \
 && rm -rf /var/lib/apt/lists/* \
 && useradd -m -s /bin/sh test && echo 'test:test' | chpasswd \
 && echo 'hello from inetutils-telnetd' > /home/test/hello.txt
COPY showenv.sh /usr/local/bin/showenv.sh
COPY entrypoint.sh /entrypoint.sh
RUN chmod +x /usr/local/bin/showenv.sh /entrypoint.sh
EXPOSE 23
# MODE=showenv (default): no login; prints what the telnet options set, then reads lines and echoes them back.
# MODE=login: real /bin/login (user test / test).
ENTRYPOINT ["/entrypoint.sh"]
