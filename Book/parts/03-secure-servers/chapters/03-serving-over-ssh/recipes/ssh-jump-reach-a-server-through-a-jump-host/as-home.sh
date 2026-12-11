#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Runs curl with HOME set to the folder <home>, so curl reads the jump host's key from
# <home>/.ssh/known_hosts and never from your own. Exits with curl's exit code.
# Usage: sh as-home.sh <home> [<curl argument>...]
mkdir -p "$1"
home=$(cd "$1" && (pwd -W 2>/dev/null || pwd))
shift
HOME=$home exec curl "$@"
