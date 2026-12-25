#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Prints a P-256 key's thumbprint (RFC 7638) as a line of a surl configuration file, for -K: the
# SHA-256 of the public key written as JSON with its members in order and no spaces, in base64url.
# Usage: sh thumbprint.sh <key file>
base64url() { openssl base64 -A | tr '+/' '-_' | tr -d '='; }
point() { openssl ec -in "$1" -pubout -outform DER 2> /dev/null | tail -c 64; }
x=$(point "$1" | head -c 32 | base64url)
y=$(point "$1" | tail -c 32 | base64url)
thumbprint=$(printf '{"crv":"P-256","kty":"EC","x":"%s","y":"%s"}' "$x" "$y" | openssl dgst -sha256 -binary | base64url)
echo "dpop-bind = \"$thumbprint\""
