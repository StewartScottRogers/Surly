#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Prints the public key of the WireGuard private key in <file>, as `wg pubkey` does. The 16
# bytes in front turn 32 raw bytes into the private key file format openssl reads.
# Usage: sh public-key.sh <file>
{ printf '\060\056\002\001\000\060\005\006\003\053\145\156\004\042\004\040'; openssl base64 -d -in "$1"; } |
  openssl pkey -inform DER -pubout -outform DER | tail -c 32 | openssl base64
