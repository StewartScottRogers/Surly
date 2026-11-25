FROM debian:bookworm-slim
RUN apt-get update && apt-get install -y --no-install-recommends dictd dict-jargon \
 && rm -rf /var/lib/apt/lists/* \
 && dictdconfig -w
# Debian's dictd.conf listens on, and allows, localhost only; open both so published ports work.
COPY dictd.conf /etc/dictd/dictd.conf
EXPOSE 2628
CMD ["dictd", "-d", "nodetach", "--listen-to", "0.0.0.0"]
