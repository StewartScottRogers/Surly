#!/bin/bash
# ROLE=proxy|server: make a throw-away Ed25519 cert in the role's dir (as the upstream Makefile does)
# then run the upstream run.sh. ROLE=client: run the upstream client (TESTCASE=ping|http|http3|filtertcp|filetransfer).
set -e
case "$ROLE" in
  proxy|server)
    cd /opt/$ROLE
    [ -f cert.pem ] || openssl req -new -x509 -newkey Ed25519 -keyout key.pem -out cert.pem -days 10 \
      -subj "/CN=$ROLE" -nodes 2>/dev/null
    exec bash ./run.sh ;;
  client) cd / && exec /opt/client/client ;;
  *) echo "set ROLE=proxy|server|client" >&2; exit 2 ;;
esac
