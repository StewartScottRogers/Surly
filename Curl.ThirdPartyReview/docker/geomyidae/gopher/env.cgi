#!/bin/sh
# geomyidae CGI: $1 = search string, $2 = arguments, $3 = host, $4 = port; prints them back.
echo "search=$1"
echo "arguments=$2"
echo "host=$3 port=$4"
echo "tls=${GOPHERS:-<unset>}"
