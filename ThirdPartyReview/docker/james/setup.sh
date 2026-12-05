#!/bin/sh
# Adds the test user through WebAdmin. Usage: setup.sh <container-name> <webadmin-host-port>
# WebAdmin wants the per-run random password James prints in its log ("Generated WebAdmin password: ...").
# Test values only: user test@localhost, password test123 (the domain "localhost" is the image default).
N=${1:?container}; P=${2:?webadmin port}
PW=$(docker logs "$N" 2>&1 | sed -n 's/.*Generated WebAdmin password: //p' | tail -1)
curl -sS -H "Password: $PW" -X PUT "http://127.0.0.1:$P/domains/localhost" -o /dev/null -w "domain %{http_code}\n"
curl -sS -H "Password: $PW" -H "Content-Type: application/json" -X PUT "http://127.0.0.1:$P/users/test@localhost" --data-binary '{"password":"test123"}' -o /dev/null -w "user %{http_code}\n"
