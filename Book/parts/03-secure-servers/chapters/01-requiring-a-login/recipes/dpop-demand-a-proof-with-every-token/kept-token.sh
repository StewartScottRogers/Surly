#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Prints the access token in a curl token cache as a line of a curl configuration file, for -K:
# what a thief who copied the token would send. Usage: sh kept-token.sh <cache folder>
sed -n 's/.*"access_token": "\([^"]*\)".*/oauth2-bearer = "\1"/p' "$1/curl-oauth2-tokens.json"
