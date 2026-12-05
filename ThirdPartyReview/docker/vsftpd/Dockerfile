FROM debian:bookworm-slim
RUN apt-get update && apt-get install -y --no-install-recommends vsftpd openssl tini \
 && rm -rf /var/lib/apt/lists/* \
 && useradd -m -s /bin/sh test && echo 'test:test' | chpasswd \
 && echo 'hello from vsftpd' > /home/test/hello.txt && chown test:test /home/test/hello.txt \
 && mkdir -p /etc/vsftpd/ssl /var/run/vsftpd/empty \
 && openssl req -x509 -newkey rsa:2048 -nodes -days 3650 -subj "/CN=localhost" \
      -keyout /etc/vsftpd/ssl/key.pem -out /etc/vsftpd/ssl/cert.pem
COPY entrypoint.sh /entrypoint.sh
RUN chmod +x /entrypoint.sh
EXPOSE 21
ENTRYPOINT ["/usr/bin/tini", "--", "/entrypoint.sh"]
