#!/bin/sh
# Makes the test content at every start (nothing secret), then runs nginx.
#   /srv/new.bin (+ new.bin.zsync, block size 2048) : 1 MiB of seeded pseudo-random data
#   /srv/old.bin : new.bin with 3 changed 100-byte regions and 4 KiB cut out -> the seed a client already has
#   /srv/abs.bin.zsync : same file, control file with an ABSOLUTE URL (http://$ZHOST/new.bin)
#   /srv/bad.bin.zsync : control file whose SHA-1 does not match new.bin (a client must reject the result)
# Any other command runs instead (e.g. zsync as a client).
set -e
if [ "$#" -gt 0 ]; then exec "$@"; fi
mkdir -p /srv; cd /srv
SIZE=${SIZE:-1048576}
head -c "$SIZE" /dev/urandom > new.bin
cp new.bin old.bin
for off in 10000 400000 900000; do printf 'CHANGED-BLOCK-%086d' 0 | dd of=old.bin bs=1 seek=$off conv=notrunc 2>/dev/null; done
# cut 4 KiB out of the middle (shifts later blocks: rolling checksum must re-find them)
{ head -c 600000 old.bin; tail -c +604097 old.bin; } > old2.bin && mv old2.bin old.bin
zsyncmake -b 2048 -u new.bin -o new.bin.zsync new.bin
zsyncmake -b 2048 -u "http://${ZHOST:-127.0.0.1}/new.bin" -o abs.bin.zsync new.bin
sed 's/^SHA-1: .*/SHA-1: 0000000000000000000000000000000000000000/' new.bin.zsync > bad.bin.zsync
sha1sum new.bin old.bin > SHA1SUMS
echo "zsync content ready:"; cat SHA1SUMS; head -n 8 new.bin.zsync | sed 's/^/  /'
exec nginx -g 'daemon off;'
