#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Saves <user> and <password> in Windows Credential Manager as the generic credential <name>,
# runs curl with the rest of the arguments, then deletes the credential again, so the store
# is left as it was. Exits with curl's exit code.
# Usage: sh with-a-saved-password.sh <name> <user> <password> [<curl argument>...]
name=$1; user=$2; password=$3; shift 3

# Git Bash would otherwise rewrite cmdkey's /generic: and /delete: switches as paths.
export MSYS2_ARG_CONV_EXCL='*'
cmdkey /generic:"$name" /user:"$user" /pass:"$password" > /dev/null || exit 1
trap 'cmdkey /delete:"$name" > /dev/null' EXIT

curl "$@"
