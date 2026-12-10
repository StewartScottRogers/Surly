#!/bin/sh
# Build time: start geminabox, upload the fixture gems through its own POST /upload, stop it.
set -e
cd /app && rackup -s webrick -o 127.0.0.1 -p 9292 /app/config.ru >/tmp/preload.log 2>&1 &
pid=$!
for i in $(seq 1 30); do ruby -rnet/http -e 'Net::HTTP.get(URI("http://127.0.0.1:9292/"))' 2>/dev/null && break; sleep 1; done
for g in /fixture/*.gem; do
  ruby -rnet/http -e 'u=URI("http://127.0.0.1:9292/upload"); r=Net::HTTP::Post.new(u); r.set_form([["file", File.open(ARGV[0])]], "multipart/form-data"); r["Accept"]="text/plain"; res=Net::HTTP.start(u.host,u.port){|h| h.request(r)}; puts "#{File.basename(ARGV[0])}: #{res.code}"' "$g"
done
kill $pid; wait $pid 2>/dev/null || true
ls -R /data | head -20
