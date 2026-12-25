#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Prints a known-hosts line for the SSH server on <port> of this machine: its address in
# OpenSSH's [host]:port form, then the type and public key from <key>.pub.
# Usage: sh trust.sh <port> <key>
printf '[127.0.0.1]:%s %s\n' "$1" "$(cut -d ' ' -f 1,2 "$2.pub")"
