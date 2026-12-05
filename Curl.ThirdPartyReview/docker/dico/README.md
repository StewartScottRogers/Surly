# curlreview/dico:1

GNU Dico 2.12 `dicod` (Debian trixie `dicod=2.12-3`, digest-pinned base): a second DICT server besides
`curlreview/dictd:1`. It serves the Jargon File (`dict-jargon`, dictd format) through Dico's `dictorg` module, so both
servers answer from the same data. Dico offers more match strategies than dictd (`lev`, `nlev`, `dlev`, `ndlev`, `re`,
`regexp`, `soundex`, ...) and the `mime` and `xversion` capabilities.

Build: `docker build -t curlreview/dico:1 .`

Run: `docker run -d --name <id>-dico --hostname dico -p 127.0.0.1:<P>:2628 curlreview/dico:1`

Smoke (2026-12-02, Git for Windows curl 8.22 and WSL curl 8.18; identical output after the banner line):

    curl -sS dict://127.0.0.1:<P>/d:hacker:jargon         -> 150 1 definitions found ... 151 "hacker" jargon ...
    curl -sS dict://127.0.0.1:<P>/m:hack                  -> 152 3 matches (default strategy: ack, hack, whack)
    curl -sS dict://127.0.0.1:<P>/m:hack:jargon:prefix    -> 152 19 matches
    curl -sS dict://127.0.0.1:<P>/show:db                 -> 110 1 databases present / jargon
    curl -sS dict://127.0.0.1:<P>/show:strat              -> 111 10 strategies present
    curl -sS dict://127.0.0.1:<P>/d:nosuchwordzz          -> 552 No match (curl exit 0)
    curl -sS dict://127.0.0.1:<P>/d:hacker:nodb           -> 550 invalid database (curl exit 0)

Gotchas:
- The `220` banner carries a per-connection msg-id (`<N.unixtime@dico>`): drop line 1 before diffing two runs.
- The default `MATCH` strategy differs from dictd's (dictd: exact/prefix; dico: Levenshtein-like), so `m:` without a
  strategy gives different lists on the two servers. Name the strategy when comparing servers.
- `dicod` logs "restart (SIGHUP) will not work" at start: harmless.
