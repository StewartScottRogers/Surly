#!/bin/sh
# Self-signed key and certificate are made at every start (never stored). Ports (container side):
#   8441  nghttpd TLS h2, tiny flow-control windows: stream and connection receive window 2^4-1 = 15 bytes (uploads)
#   8442  nghttpd TLS h2, small HPACK tables: SETTINGS_HEADER_TABLE_SIZE 64, encoder table 64
#   8443  nghttpd TLS h2, sends trailers (x-trailer-a, x-trailer-b) after every response body
#   8444  nghttpd h2c (prior knowledge, no TLS), tiny windows + small HPACK + trailers together
#   8445  nghttpx TLS h2 front end (tiny frontend windows 2^4-1, HPACK 64) -> nghttpd h2c on 8444
# All nghttpd ports echo the body back for POST/PUT (--echo-upload). Files in /srv: hello.txt, 1m.bin (random, made
# at start; its SHA-256 is printed in the log).
# Env: HOST (certificate name, default localhost). WIN (window bits, default 4). HPACK (table size, default 64).
set -e
H=${HOST:-localhost}; WIN=${WIN:-4}; HP=${HPACK:-64}
mkdir -p /tls /srv
openssl req -x509 -newkey rsa:2048 -nodes -keyout /tls/key.pem -out /tls/cert.pem -days 30 -subj "/CN=$H" \
  -addext "subjectAltName=DNS:$H,DNS:localhost,IP:127.0.0.1" 2>/dev/null
echo "hello from nghttpd" > /srv/hello.txt
head -c 1048576 /dev/urandom > /srv/1m.bin
echo "1m.bin sha256: $(sha256sum /srv/1m.bin | cut -d' ' -f1)"
K="/tls/key.pem /tls/cert.pem"
C="-d /srv --echo-upload -a 0.0.0.0"
nghttpd $C -w $WIN -W $WIN 8441 $K &
nghttpd $C --header-table-size=$HP --encoder-header-table-size=$HP 8442 $K &
nghttpd $C --trailer="x-trailer-a: one" --trailer="x-trailer-b: two" 8443 $K &
nghttpd $C --no-tls -w $WIN -W $WIN --header-table-size=$HP --encoder-header-table-size=$HP \
  --trailer="x-trailer-a: one" 8444 &
sleep 1
echo "ready: tiny-window=8441 hpack=$HP:8442 trailers=8443 h2c-all=8444 nghttpx=8445"
exec nghttpx --frontend='0.0.0.0,8445' --backend='127.0.0.1,8444;;proto=h2' \
  --frontend-http2-window-size=$(( (1 << WIN) - 1 )) --frontend-http2-connection-window-size=$(( (1 << WIN) - 1 )) \
  --frontend-http2-encoder-dynamic-table-size=$HP --frontend-http2-decoder-dynamic-table-size=$HP \
  --no-ocsp --workers=1 --log-level=WARN $K
