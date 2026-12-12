#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Writes the known-hosts file <file> with one line: the jump host's address in OpenSSH's
# [host]:port form, then the key type and public key from <key>.pub.
# Usage: sh trust.sh <file> <port> <key>
printf '[127.0.0.1]:%s %s\n' "$2" "$(cut -d ' ' -f 1,2 "$3.pub")" > "$1"
