# IIS with Windows Authentication (plan; not yet run)

**Purpose:** a real Microsoft server for HTTP `--ntlm`, `--negotiate`, `--anyauth` and `-u :`. Git for Windows curl
(Schannel) uses Windows SSPI for these, and IIS is the server it is built to talk to. Today they are tested only
against Python mocks and Samba.

**What the session finds:** NTLM type 1/2/3 errors, NTLM's connection binding (reuse vs a new connection), Negotiate
falling back to NTLM when there is no Kerberos, `--anyauth` choosing among `Negotiate` and `NTLM` challenges, and
credentials on redirects. Kerberos itself needs a domain, so this setup tests Negotiate→NTLM only.

## Why it needs its own session

Docker Desktop runs either Linux containers or Windows containers, not both. Switching to Windows containers stops
every Linux test server, so no review can run during this session.

## Machine facts (checked 2026-11-25)

- Windows 11 Pro build 26300; the image is Windows Server 2025 (build 26100). Builds differ, so the container must
  run with **Hyper-V isolation** (`--isolation=hyperv`, the default on Windows 11).
- Hyper-V's container service (`vmcompute`) is running.
- Docker's switch tool: `%LOCALAPPDATA%\Programs\DockerDesktop\DockerCli.exe`.

## Steps (about 1 hour)

1. Make sure no review or smoke test is running (`docker ps` empty).
2. Switch engines: `& "$env:LOCALAPPDATA\Programs\DockerDesktop\DockerCli.exe" -SwitchWindowsEngine`
   (or Docker Desktop tray menu → "Switch to Windows containers"). Check: `docker version --format '{{.Server.Os}}'`
   prints `windows`.
3. Pull the base (2–3 GB, from mcr.microsoft.com, not rate-limited):
   `docker pull mcr.microsoft.com/windows/servercore/iis:20261110-windowsservercore-ltsc2025`
4. Build: `docker build -t curlreview/iis:1 docker/iis`
5. Run: `docker run -d --name smoke-iis --isolation=hyperv -p 39800:80 curlreview/iis:1`
   (Windows containers may not accept a `127.0.0.1:` host IP in `-p`; if refused, publish on all interfaces and keep
   the session short.)
6. Smoke with Git for Windows curl (the reference that matters here):
   - `curl -s http://127.0.0.1:39800/hello.txt` → anonymous page, 200.
   - `curl -s -o NUL -w "%{http_code}" http://127.0.0.1:39800/auth/hello.txt` → 401 with
     `WWW-Authenticate: Negotiate` and `WWW-Authenticate: NTLM`.
   - `curl -s --ntlm -u curltest:Curl-Review-2026! http://127.0.0.1:39800/auth/hello.txt` → 200.
   - `curl -s --negotiate -u curltest:Curl-Review-2026! …` → 200 (Negotiate → NTLM).
   - `curl -s --anyauth -u curltest:Curl-Review-2026! …` → 200.
   - Wrong password with each → 401.
   - Also try WSL curl (`--ntlm`); WSL reaching a Windows-container port is untested.
7. Record the result in `TestServers.md` (pin the image digest; 🔵 for `curlreview/iis:1`), then
   `docker rm -fv smoke-iis`.
8. Switch back: `& "$env:LOCALAPPDATA\Programs\DockerDesktop\DockerCli.exe" -SwitchLinuxEngine`; check
   `docker version --format '{{.Server.Os}}'` prints `linux` and `docker images` still lists the Linux images.

## Risks

- The Dockerfile is a draft: the `Set-WebConfigurationProperty` location paths and the `IIS_IUSRS` membership may
  need adjusting on first build.
- The Windows image and the Hyper-V isolation VM use several GB of disk and RAM.
- Switching engines restarts Docker; Linux images and volumes are kept, but anything running stops.
