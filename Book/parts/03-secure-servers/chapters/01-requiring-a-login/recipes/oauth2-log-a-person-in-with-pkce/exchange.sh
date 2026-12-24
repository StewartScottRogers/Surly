#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# The same flow one request at a time, asking for an ID token too. Gets one code for the proof
# key of RFC 7636 appendix B, then presents it once for each verifier given.
# Usage: sh exchange.sh <base URL> <redirect port> <verifier> [<verifier> ...]
base=$1
redirect="http://127.0.0.1:$2/"
shift 2
challenge=E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM
query="response_type=code&client_id=notes&redirect_uri=$redirect&scope=openid%20email&nonce=n-123"
query="$query&code_challenge=$challenge&code_challenge_method=S256"
back=$(curl -sS --cacert server.pem -u alice:secret -o page.txt -w "%{redirect_url}" "${base}oauth2/authorize?$query")
code=$(printf '%s' "$back" | sed 's/.*[?&]code=\([^&]*\).*/\1/')
for verifier in "$@"; do
  curl -sS --cacert server.pem -d grant_type=authorization_code -d client_id=notes -d "code=$code" \
    -d "redirect_uri=$redirect" -d "code_verifier=$verifier" "${base}oauth2/token"
  echo
done
