# Curl bug report, 2026-12-09T1223

From the Surly book factory (batch-17, ADR-0023 coverage recipes). Every finding was re-run on 2026-12-09 against the pinned release:

- **Curl:** v0.4.0-preview.15 (commit 84fd97cf7d), win-x64 (`curl` and `Surly.Curl.Api` from nuget.org 0.4.0-preview.15).
- **Surl:** v0.1.18 (commit 5d6d81c42) as the server.
- **Platform:** Windows 11 x64.
- **Reference:** C curl 8.18.0 (libssh2 1.11.1) in WSL, and OpenSSH 10.5p1.

| # | Severity | Area | Finding |
|---|---|---|---|
| 1 | High | scp, sftp (SSH) | An SSH server with an ed25519 host key cannot be reached: "Unable to exchange encryption keys" (exit 2). C curl and OpenSSH reach the same server |
| 2 | High | Curl.Api, scp | Every `scp://` upload through Curl.Api throws `CurlException: SCP requires a known file size for upload`, even with a `byte[]` body whose length is known. `curl -T` uploads fine |
| 3 | Medium | abfs | `abfs://` always speaks TLS, so it cannot reach a plain-HTTP Data Lake endpoint (Surl's `abfs://` listener, an emulator). In Hadoop's ABFS driver, `abfs` is the plain scheme and `abfss` the TLS one |

These recipes wait for the fixes: `scp-copy-a-file-both-ways-in-csharp` (1 and 2, tasks 0373), and `abfs-read-and-write-a-data-lake-file` with its C# and agent twins (3, tasks 0339, 0353, 0354).

---

## 1. An ed25519 SSH host key fails the key exchange

- **Severity:** High. ed25519 is the default key type of `ssh-keygen` and of new OpenSSH servers, so many real SSH servers have only that host key.
- **Repro** (Git Bash on Windows, in an empty folder):

```
mkdir store && printf 'x\n' > store/a.txt
ssh-keygen -q -t ed25519 -N "" -f host_key
surl --directory store --hostkey host_key -u alice:s3cret scp://0.0.0.0:47816/ &
curl -sS -k -u alice:s3cret scp://127.0.0.1:47816/a.txt; echo "exit=$?"
```

- **Observed:** `curl: (2) Failure establishing ssh session: -5, Unable to exchange encryption keys`, then `exit=2`. Curl.Api gives the same through `CurlException` (`Failure establishing ssh session: -5, Unable to exchange encryption keys`).
- **Expected:** prints `x`, exit 0.
- **Reference:** against the same server, C curl 8.18.0 in WSL (`curl -sS -k -u alice:s3cret scp://<host>:47816/a.txt`) prints `x` and exits 0. OpenSSH (`ssh -p 47816 alice@127.0.0.1`) completes the key exchange and reaches authentication. So the server is fine.
- **With an RSA host key** (`ssh-keygen -t rsa -b 3072`), the same command works.
- **Likely cause:** the SSH layer does not offer `ssh-ed25519` as a host key algorithm, or does not offer a key exchange that pairs with it.

## 2. Curl.Api: every scp:// upload throws "SCP requires a known file size for upload"

- **Severity:** High. Uploading over SCP is impossible from Curl.Api; the same transfer works from the `curl` command and from curl-mcp.
- **Repro:** the book recipe `Book/parts/03-secure-servers/chapters/03-serving-over-ssh/recipes/scp-copy-a-file-both-ways-in-csharp/`. Its `setup:` line is `ssh-keygen -t rsa -b 3072 -N "" -f host_key`; then run `dotnet run program.cs -- copy`. The failing call, from `program.cs`:

```csharp
byte[] release = Encoding.UTF8.GetBytes("release 42");
var request = new CurlRequest(HttpMethod.Put, new Uri($"scp://127.0.0.1:{port}/deploy.txt"))
{
    Authentication = new CurlAuthenticationOptions { UserName = "alice", Password = "s3cret" },
    Ssh = new CurlSshOptions { HostPublicKeySha256 = pin },
} with { Body = release };
await client.SendAsync(request, CancellationToken.None);
```

- **Observed:** `Unhandled exception. Curl.Api.Errors.CurlException: SCP requires a known file size for upload`, at `CurlException.ThrowIfFailed` from `TransferCancellation.ThrowIfFailed`. The author lane found the same with a `Stream` body of known length, and with `HttpMethod.Post`.
- **Expected:** the file is uploaded. The body's length is known, so Curl.Api should set the upload size (libcurl's `CURLOPT_INFILESIZE_LARGE`) before an SCP transfer.
- **Contrast:** in the same recipe, the download (`dotnet run program.cs -- download`) prints `download: release 42`. The console recipe `scp-copy-a-file-both-ways` uploads with `curl -T` and is verified against the same pins.

## 3. abfs:// always uses TLS, so a plain-HTTP Data Lake endpoint cannot be reached

- **Severity:** Medium. It blocks emulators and test servers such as Surl, which serve `abfs://` over plain HTTP. Production Azure accounts use `abfss://`.
- **Repro:**

```
mkdir -p store/data && printf 'hello from abfs\n' > store/data/hello.txt
surl --directory store --user :t0ken-abc abfs://127.0.0.1:47811/ &
curl -sS --oauth2-bearer t0ken-abc abfs://data@127.0.0.1:47811/hello.txt; echo "exit=$?"
curl -sS --proto-default http --oauth2-bearer t0ken-abc abfs://data@127.0.0.1:47811/hello.txt; echo "exit=$?"
curl -s -o /dev/null -w "%{http_code}\n" http://127.0.0.1:47811/data/hello.txt
```

- **Observed:** both `abfs://` commands end with `curl: (35) schannel: next InitializeSecurityContext failed: SEC_E_INVALID_TOKEN`, exit 35: curl starts TLS against a plain listener. The last command gets `401` over `http://`, so the listener answers plain HTTP.
- **Expected:** `abfs://` speaks plain HTTP and `abfss://` speaks TLS, as in Hadoop's ABFS driver, where the two schemes differ only in that. Surl's `abfs://` listener is plain HTTP by its own design (Surl ADR-0109 decision 6). Its conformance row AzureStorage:Surl-Tls-2 notes that the port's client cannot be tested live against it.
- **Also:** `curl --extended-help` (azure-storage) does not say that `abfs://` uses TLS. If TLS for `abfs://` is intended, the help should say so and point to a way to reach a plain endpoint.

## Closed 2026-12-10

All three items are fixed in Curl v0.4.0-preview.16 (71898cc1a4), and the book is pinned to it:
item 1 BL-6604, item 2 BL-6605, item 3 BL-6606. Re-pin CI run 48489894002 passed on Windows, Linux and macOS.
