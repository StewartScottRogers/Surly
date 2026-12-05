# curlreview/dictd:1

dictd 1.13.0 (Debian bookworm) with one database, `jargon` (The Jargon File 4.4.7, package dict-jargon).
Port 2628. No auth. `dictd.conf` opens listen address and access to all clients.

Build: `docker build -t curlreview/dictd:1 .`

Run: `docker run -d --name dictd --hostname dictd -p 127.0.0.1:<P>:2628 curlreview/dictd:1`
(Set `--hostname`: the 220 banner contains the hostname and kernel version; pin the hostname for diffs.)

Smoke:

    curl dict://127.0.0.1:<P>/d:hacker               -> 150 1 definitions retrieved / 151 "hacker" jargon ...
    curl dict://127.0.0.1:<P>/show:db                -> 110 1 databases present / jargon "The Jargon File ..."
    curl dict://127.0.0.1:<P>/m:hack:jargon:prefix   -> 152 19 matches found
