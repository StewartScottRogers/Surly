FROM debian:sid-20261123-slim@sha256:221cb1673dc474811ff69c5d40750ad1c7043b45df553072709a58328b6a156e
RUN apt-get update && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends \
      livemedia-utils=2026.11.22-1 \
 && rm -rf /var/lib/apt/lists/*
COPY make-wav.sh /usr/local/bin/make-wav.sh
# Test media: 3 s of 8 kHz 16-bit mono PCM (a 440 Hz-ish square wave), served as /test.wav.
RUN chmod +x /usr/local/bin/make-wav.sh && mkdir -p /media && /usr/local/bin/make-wav.sh /media/test.wav
WORKDIR /media
# live555MediaServer serves files from the current directory: RTSP on 554 (falls back to 8554),
# RTSP-over-HTTP tunnelling on 80/8000/8080 (first free).
EXPOSE 554 8000
CMD ["live555MediaServer"]
