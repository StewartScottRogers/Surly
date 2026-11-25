FROM alpine:3.20.9
RUN apk add --no-cache libcoap=4.3.4a-r0 openssl \
 && mkdir -p /etc/coap \
 && openssl req -x509 -newkey rsa:2048 -nodes -days 3650 -subj "/CN=coap.test.local" \
      -addext "subjectAltName=DNS:localhost,DNS:coap.test.local,IP:127.0.0.1" \
      -keyout /etc/coap/key.pem -out /etc/coap/cert.pem \
 && cat /etc/coap/cert.pem /etc/coap/key.pem > /etc/coap/server.pem
EXPOSE 5683/udp 5683/tcp 5684/udp 5684/tcp
# UDP+TCP CoAP on 5683; DTLS+TLS (coaps / coaps+tcp) on 5684 with PSK identity "curl" key "secretPSK"
# and a self-signed PKI cert generated at build time (-n: no client cert required). -d 20: allow PUT to create up to 20 resources.
# Get the cert for clients with: docker cp <container>:/etc/coap/cert.pem .
ENTRYPOINT ["coap-server-openssl", "-A", "0.0.0.0", "-p", "5683", "-d", "20", "-v", "6", \
            "-h", "curl", "-k", "secretPSK", "-c", "/etc/coap/server.pem", "-n"]
