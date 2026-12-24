#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Prints the token and the proof that curl -v showed as two lines of a curl configuration file.
# Usage: sh kept-proof.sh <file holding curl -v's output>
tr -d '\r' < "$1" | sed -n 's/^> \(DPoP: .*\)$/header = "\1"/p; s/^> \(Authorization: DPoP .*\)$/header = "\1"/p'
