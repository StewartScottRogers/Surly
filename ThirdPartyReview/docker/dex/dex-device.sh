#!/bin/bash
# usage: dex-device.sh <issuer> <approve|rejected>   (needs ddev.json from /device/code in cwd)
C="/c/Program Files/Git/ucrt64/bin/curl.exe"; P=$1
UC=$(node -e 'console.log(require("./ddev.json").user_code)')
rm -f djar.txt; "$C" -s -L -b djar.txt -c djar.txt -o /dev/null -d user_code=$UC "$P/device/auth/verify_code"
U=$("$C" -s -L -b djar.txt -c djar.txt -o appr.html -w "%{url_effective}" "$P/auth/mock?client_id=curl-cli&redirect_uri=%2Fdex%2Fdevice%2Fcallback&response_type=code&scope=openid&state=$UC")
REQ=$(grep -o 'name="req" value="[^"]*"' appr.html | head -1 | sed 's/.*value="//; s/"$//')
"$C" -s -L -b djar.txt -c djar.txt -o fin.html -w "approval POST: %{http_code}\n" -d req=$REQ -d approval=$2 "$U"
grep -o '<h2[^<]*<\|<p>[^<]*' fin.html | head -2
