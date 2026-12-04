# SRS 7 RTSP — `ossrs/srs:v7.0.218`

Pulled image (🟢, `ossrs/srs@sha256:36c11cac65adac3e392da905d432df6a497e640ad58d177df958bf7e2e96386e`) used only as a
**third RTSP implementation** (besides mediamtx and live555). SRS 7 serves RTSP playback (TCP interleaved) of streams
published to it by RTMP; the image's own `conf/rtsp.conf` turns that on (`rtsp_server` on 8554, `rtmp_to_rtsp on`).
RTMP is only the internal feed: curl 8.22 and the port both lack RTMP, so it is out of scope.

Run (publisher = ffmpeg from the cached `bluenviron/mediamtx:1.21.4-ffmpeg`):

    docker network create <id>-net
    docker run -d --name <id>-srs --network <id>-net -e CANDIDATE=127.0.0.1 -p 127.0.0.1:<P>:8554 \
      ossrs/srs:v7.0.218 ./objs/srs -c conf/rtsp.conf
    docker run -d --name <id>-pub --network <id>-net --entrypoint ffmpeg bluenviron/mediamtx:1.21.4-ffmpeg \
      -hide_banner -loglevel error -re -f lavfi -i testsrc=size=320x240:rate=25 -f lavfi -i sine=frequency=440 \
      -c:v libx264 -preset ultrafast -tune zerolatency -g 25 -bf 0 -c:a aac -f flv rtmp://<id>-srs/live/test

Smoke (2026-12-02):

    curl -sS -i rtsp://127.0.0.1:<P>/live/test     (Git for Windows 8.22 and WSL 8.18, identical)
      -> RTSP/1.0 200 OK, CSeq: 1, Server: SRS/7.0.218(Kai), Public: DESCRIBE, OPTIONS, PLAY, SETUP, TEARDOWN
    curl -sS -i --request-target "*" rtsp://127.0.0.1:<P>/   -> same 200
    ffprobe -rtsp_transport tcp rtsp://<id>-srs:8554/live/test   (in the mediamtx-ffmpeg image, same network)
      -> DESCRIBE/SETUP/PLAY: aac 44100 Hz mono + h264 320x240 25 fps

Gotchas:
- Reference curl can only send OPTIONS from the command line; DESCRIBE/SETUP/PLAY are proven with ffprobe.
- Until the publisher runs, the stream does not exist. OPTIONS still answers 200.
- `CANDIDATE` is for SRS's WebRTC side and only silences a warning here.

Re-confirmed 2026-12-04 (port 39480): both curls OPTIONS 200 `Server: SRS/7.0.218(Kai)`; ffprobe aac 44100 + h264 320x240; ffprobe on `/live/nope` → DESCRIBE 404.
