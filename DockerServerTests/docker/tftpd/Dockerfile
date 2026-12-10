FROM alpine:3.20
RUN apk add --no-cache tftp-hpa \
 && mkdir -p /srv/tftp && echo 'hello from tftpd' > /srv/tftp/hello.txt \
 && head -c 100000 /dev/urandom > /srv/tftp/big.bin \
 && chown -R nobody:nobody /srv/tftp && chmod 777 /srv/tftp
EXPOSE 69/udp
# -L foreground, -c allow creating new files (uploads), -s chroot, -u run as nobody, -vvv log to stderr
# -R limits the ephemeral data ports so they can be published (TFTP data comes from a new port).
ENV PORT_RANGE=6900:6909
CMD ["sh", "-c", "exec in.tftpd -L -vvv -c -s -u nobody -R $PORT_RANGE /srv/tftp"]
