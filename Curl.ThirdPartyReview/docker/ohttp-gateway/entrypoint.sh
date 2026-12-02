#!/bin/sh
# Generates a throw-away OBLIVIOUS_GATEWAY_SEED when none is given (never commit a seed).
# Any first argument other than "gateway" is executed instead (e.g. ohttp-client ...).
set -e
if [ "$#" -gt 0 ] && [ "$1" != gateway ]; then exec "$@"; fi
[ "$#" -gt 0 ] && shift
if [ -z "$OBLIVIOUS_GATEWAY_SEED" ]; then
  OBLIVIOUS_GATEWAY_SEED=$(head -c 32 /dev/urandom | xxd -p -c 64); export OBLIVIOUS_GATEWAY_SEED
  echo "generated a random OBLIVIOUS_GATEWAY_SEED (keys change on every start)"
fi
if [ "$ALLOWED_ONLY" = 1 ]; then exec oblivious-gateway --config "$OBLIVIOUS_GATEWAY_CONFIG" "$@"; fi
exec oblivious-gateway --config "$OBLIVIOUS_GATEWAY_CONFIG" --allow-any-target "$@"
