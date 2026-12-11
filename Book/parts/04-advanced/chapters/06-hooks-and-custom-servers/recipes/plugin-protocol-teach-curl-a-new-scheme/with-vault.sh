#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Runs its arguments with helpers/ first on PATH, where curl looks for curl-proto-vault.
# Usage: sh with-vault.sh <command> [<argument>...]
chmod +x helpers/curl-proto-vault
PATH="$PWD/helpers:$PATH"
export PATH
exec "$@"
