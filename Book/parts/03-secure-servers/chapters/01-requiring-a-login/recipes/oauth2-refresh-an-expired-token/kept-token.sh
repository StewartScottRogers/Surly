#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Prints a token from the cache as a line of a curl configuration file, for -K.
# Usage: sh kept-token.sh access_token|refresh_token <cache folder>
token=$(sed -n "s/.*\"$1\": \"\([^\"]*\)\".*/\1/p" "$2/curl-oauth2-tokens.json")
case $1 in
  access_token) echo "oauth2-bearer = \"$token\"" ;;
  refresh_token) echo "data = \"refresh_token=$token\"" ;;
esac
