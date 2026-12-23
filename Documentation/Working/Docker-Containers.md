<!-- Copyright (c) 2026 Stewart Rogers. -->
# Docker containers used while working on the book

Look here before starting a container, and reuse a listed one if it fits. Add each one used: image, exact tag or digest, command, date and why. The fitness reviews keep their own list in `DockerServerTests/TestServers.md`.

## HTTP

- `debian:trixie` (upstream curl 8.14.1) and `debian:sid` (upstream curl 8.24.0), 2026-12-13: `docker run --rm -v <recipe>:/r:ro <image> sh`, with curl and python3 from apt. An unmodified upstream curl on Linux to compare exit codes with. Two, because they differ: `-f --retry` past `--retry-max-time` exits 0 up to 8.23.0 and 22 from 8.24.0.
- `mcr.microsoft.com/dotnet/sdk:11.0`, 2026-12-13, with `--privileged` to narrow `ip_local_port_range`. Runs a recipe's C# on Linux while another connection holds one of its local ports.
