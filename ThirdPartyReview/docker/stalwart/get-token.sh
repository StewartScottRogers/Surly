#!/bin/sh
# Get a Stalwart OAuth access token for alice@test.local without a browser (dynamic client + PKCE + /api/auth).
# Usage: get-token.sh https://127.0.0.1:<443-port>   -> prints the access token
B=$1; C=${CURL:-curl}
CID=$($C -sk -X POST $B/auth/register -H 'Content-Type: application/json' -d '{"client_name":"curlreview","redirect_uris":["http://127.0.0.1/cb"],"token_endpoint_auth_method":"none","grant_types":["authorization_code","refresh_token"],"response_types":["code"],"scope":"urn:ietf:params:oauth:scope:mail"}' | sed -E 's/.*"client_id":"([^"]+)".*/\1/')
VER=curlreviewverifier0123456789abcdefghijklmnopqrstuvwxyz
CH=$(printf %s "$VER" | openssl dgst -sha256 -binary | openssl base64 -A | tr '+/' '-_' | tr -d '=')
Q="response_type=code&client_id=$CID&redirect_uri=http%3A%2F%2F127.0.0.1%2Fcb&scope=urn%3Aietf%3Aparams%3Aoauth%3Ascope%3Amail&state=s1&code_challenge=$CH&code_challenge_method=S256"
TOK=$($C -sk -X POST $B/api/auth -H 'Content-Type: application/json' -d "{\"type\":\"authCode\",\"accountName\":\"alice@test.local\",\"accountSecret\":\"Curl-Review-Pass-2026\",\"query\":\"$Q\"}" | sed -E 's/.*"token":"([^"]+)".*/\1/')
CODE=$($C -sk -X POST $B/api/auth -H 'Content-Type: application/json' -d "{\"type\":\"authConsent\",\"token\":\"$TOK\",\"query\":\"$Q\",\"consent\":true}" | grep -o -E 'code=[^&"]+' | head -1 | cut -d= -f2)
$C -sk -X POST $B/auth/token -d grant_type=authorization_code -d "code=$CODE" -d "client_id=$CID" -d redirect_uri=http://127.0.0.1/cb -d "code_verifier=$VER" | sed -E 's/.*"access_token":"([^"]+)".*/\1/'
