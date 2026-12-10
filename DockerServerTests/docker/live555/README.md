# curlreview/live555:1

LIVE555 Media Server 1.16 (`livemedia-utils=2026.11.22-1`) on `debian:sid-20261123-slim` (digest-pinned): a second
RTSP implementation. Serves `/media/test.wav` (3 s, 8 kHz 16-bit mono PCM square wave, generated at build time by
`make-wav.sh` with perl-base) as `rtsp://<host>/test.wav`. RTSP on 554, RTSP-over-HTTP tunnelling on 80.
The image also has the protocol's own client, `openRTSP`.

Build: `docker build -t curlreview/live555:1 .`

Run: `docker run -d --name <id>-live555 -p 127.0.0.1:<P>:554 -p 127.0.0.1:<Q>:80 curlreview/live555:1`

Smoke (2026-12-02):

    curl -sS -i rtsp://127.0.0.1:<P>/test.wav     (Git for Windows 8.22 and WSL 8.18, identical)
      -> RTSP/1.0 200 OK, CSeq: 1, Public: OPTIONS, DESCRIBE, SETUP, TEARDOWN, PLAY, PAUSE, GET_PARAMETER, SET_PARAMETER
    curl -X DESCRIBE ...                          -> still sends OPTIONS (C curl's command line cannot send DESCRIBE)

  Protocol's own client, from a container on the same Docker network (`docker network create <id>-net`):

    docker run --rm --network <id>-net --entrypoint sh curlreview/live555:1 -c \
      'cd /tmp; openRTSP -t -d 2 -F out- rtsp://<id>-live555/test.wav; ls -l'
      -> OPTIONS, DESCRIBE (application/sdp, L16/8000), SETUP interleaved over TCP, PLAY; out-audio-L16-1 = 32000 bytes
    openRTSP -T 80 ... (RTSP over HTTP tunnelling)   -> GET/POST tunnel, OPTIONS ... 200 OK

Gotchas:
- No reference curl can drive DESCRIBE/SETUP/PLAY from the command line, so interleaved RTP
  (`--rtsp-transport`-style tests), GET_PARAMETER and `--rtsp-session-id` can only be compared against openRTSP's
  behaviour or the RTSP spec.
- The server's log prints the container IP in its banner and in `Content-Base`; clients on the host see the
  container IP (e.g. `rtsp://172.17.0.x/test.wav/`) in the DESCRIBE response, not 127.0.0.1.
- The `sid` package version is pinned; if Debian drops `2026.11.22-1` from sid, build from
  `snapshot.debian.org/archive/debian/20261123T000000Z` or the live555 tarball of that date.
