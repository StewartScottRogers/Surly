#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Prints the token that curl -v showed as a line of a curl configuration file, for -K.
# Usage: sh spent-token.sh <file holding curl -v's output>
tr -d '\r' < "$1" | sed -n 's/^> Authorization: PrivateToken token="\(.*\)"$/header = "Authorization: PrivateToken token=\\"\1\\""/p'
