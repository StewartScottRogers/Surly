#!/bin/sh
# Copy the unsigned zone into the writable volume; named signs it (inline-signing) on start.
set -e
cp /cfg/named.conf /etc/bind/named.conf
cp /cfg/db.example.test /var/lib/bind/db.example.test
chown -R bind:bind /var/lib/bind /var/cache/bind
exec /usr/sbin/named -u bind -f -c /etc/bind/named.conf -g
