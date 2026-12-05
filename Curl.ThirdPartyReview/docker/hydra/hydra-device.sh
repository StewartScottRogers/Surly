#!/bin/bash
# usage: hydra-device.sh <public> <admin> <user_code> [reject]
C="/c/Program Files/Git/ucrt64/bin/curl.exe"; P=$1; A=$2; UC=$3; MODE=${4:-accept}
rm -f jar.txt
loc() { "$C" -s -o /dev/null -b jar.txt -c jar.txt -w "%{redirect_url}" "$1"; }
rt() { node -e 'let s="";process.stdin.on("data",d=>s+=d).on("end",()=>{const j=JSON.parse(s);console.log(j.redirect_to||("ERR "+s))})'; }
put() { "$C" -s -X PUT "$A/admin/oauth2/auth/requests/$1" -H "Content-Type: application/json" -d "$2" | rt; }
L=$(loc "$P/oauth2/device/verify"); CH=${L#*device_challenge=}
R=$(put "device/accept?device_challenge=$CH" "{\"user_code\":\"$UC\"}")
L=$(loc "$R"); LC=${L#*login_challenge=}
if [ "$MODE" = reject ]; then R=$(put "login/reject?login_challenge=$LC" '{"error":"access_denied","error_description":"user said no"}'); loc "$R" >/dev/null; echo rejected; exit; fi
R=$(put "login/accept?login_challenge=$LC" '{"subject":"smoke-user"}')
L=$(loc "$R"); CC=${L#*consent_challenge=}
R=$(put "consent/accept?consent_challenge=$CC" '{"grant_scope":["openid","offline"]}')
L=$(loc "$R"); echo "final: $L"
