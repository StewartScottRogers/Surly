FROM debian:trixie-slim@sha256:8aa5a7bf5a1955bddbe7d74fcdd0b91ab30e74362a8b73af672b0481b35b44a0
RUN apt-get update && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends \
      atftpd=0.8.0-8 \
 && rm -rf /var/lib/apt/lists/* \
 && mkdir -p /srv/tftp && echo 'hello from atftpd' > /srv/tftp/hello.txt \
 && head -c 100000 /dev/urandom > /srv/tftp/big.bin \
 && chown -R nobody:nogroup /srv/tftp && chmod 777 /srv/tftp
EXPOSE 69/udp
# atftpd answers blksize, tsize, timeout, windowsize (RFC 7440) and multicast options.
# atftpd has no data-port range option: each transfer uses a random new UDP port.
CMD ["sh", "-c", "exec atftpd --daemon --no-fork --logfile - --verbose=7 --user nobody --group nogroup --port 69 /srv/tftp"]
