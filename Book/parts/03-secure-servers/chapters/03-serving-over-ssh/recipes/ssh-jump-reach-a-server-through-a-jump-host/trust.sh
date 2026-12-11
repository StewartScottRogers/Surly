#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Writes <home>/.ssh/known_hosts with one line: the jump host's address in OpenSSH's
# [host]:port form, then the key type and public key from host_key.pub.
# Usage: sh trust.sh <home> <port>
mkdir -p "$1/.ssh"
printf '[127.0.0.1]:%s %s\n' "$2" "$(cut -d ' ' -f 1,2 host_key.pub)" > "$1/.ssh/known_hosts"
