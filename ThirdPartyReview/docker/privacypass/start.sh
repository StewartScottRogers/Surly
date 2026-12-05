#!/bin/sh
# Starts the issuer and the origin with wrangler dev (local workerd, local R2 for keys).
# ISSUER_PORT (default 8787), ORIGIN_PORT (default 8789): listen ports inside the container. Publish them on the
#   SAME host port number (-p 127.0.0.1:39660:39660 -e ISSUER_PORT=39660) so the issuer name in challenges
#   (localhost:<port>) also works from the host.
# ISSUER_URL: what the origin fetches the directory from and names as issuer (default http://localhost:$ISSUER_PORT).
# ORIGIN_NAME: origin name put in challenges (default localhost:$ORIGIN_PORT).
ISSUER_PORT=${ISSUER_PORT:-8787}
ORIGIN_PORT=${ORIGIN_PORT:-8789}
ISSUER_URL=${ISSUER_URL:-http://localhost:$ISSUER_PORT}
ORIGIN_NAME=${ORIGIN_NAME:-localhost:$ORIGIN_PORT}
cd /pp/issuer && pnpm exec wrangler dev --env production --test-scheduled --ip 0.0.0.0 --port "$ISSUER_PORT" &
cd /pp/origin && npx wrangler dev --env production --ip 0.0.0.0 --port "$ORIGIN_PORT" \
  --var "ISSUER_URL:$ISSUER_URL" --var "ORIGIN_NAME:$ORIGIN_NAME" &
# The issuer has no key until the first rotation (privacypass-config does the same POST).
for i in $(seq 1 60); do
  if curl -fsS -X POST "http://127.0.0.1:$ISSUER_PORT/admin/rotate" >/dev/null 2>&1; then echo "issuer key rotated"; break; fi
  sleep 1
done
echo "privacypass ready: issuer :$ISSUER_PORT, origin :$ORIGIN_PORT/login"
wait
