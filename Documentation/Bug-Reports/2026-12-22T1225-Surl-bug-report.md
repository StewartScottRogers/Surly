# Surl bug report, 2026-12-22 12:25: the log no longer says why a TLS handshake failed

Build: Surl v0.4.0-preview.28 (d040a5782). Still there in v0.4.0-preview.29 (b3575d1a7) and v0.4.0-preview.30 (d33234f89), checked 2026-12-23. It worked in v0.1.18 (5d6d81c42). Found by the book's three-platform verify run, https://github.com/StewartScottRogers/Surly/actions/runs/51128297930.

| # | Fault | Book recipes it breaks | Found |
|---|---|---|---|
| 1 | Every failed TLS handshake is logged as `TLS handshake failed: The TLS handshake failed.`, with no reason | `https-log-in-with-tls-srp`, `https-log-in-with-tls-srp-in-csharp`, `https-require-a-client-certificate`, `https-require-a-client-certificate-in-csharp` | 2026-12-22 |

## 1. The reason is missing from the TLS handshake log line

```
surl --tlsuser device --tlspassword s3cret --allow-anonymous --log-file srp.log https://127.0.0.1:8443/ &
curl -sk https://127.0.0.1:8443/        # offers no SRP suite, exit 35
grep "TLS handshake failed" srp.log
```

Expected, as v0.1.18 wrote it: `TLS handshake failed: The ClientHello offers no SRP suite the server can serve.` With `--cacert` and a client that sends no certificate, or a stranger's: `TLS handshake failed: The remote certificate was rejected` and what follows.

Actual: `TLS handshake failed: The TLS handshake failed.` in both.

Cause: commit 9f521b640 (BL-2595, "keep exception text out of Networking and Content rethrows"). `Foundation/Surl.Networking.UnitLibrary/ServerTlsHandshake.cs` lines 110 and 203 now throw `TlsHandshakeException("The TLS handshake failed.", exception)` where they passed `exception.Message`, and `ServingEngine.cs` line 1030 logs only `failure.Message`. The reason is still in `InnerException`.

Why it matters: the client only sees a closed connection, so the server's log was the one place that said whether the certificate, the suite or the login was wrong.

Suggested fix: keep the exception's message as it is and have the serving engine log a reason of surl's own for the known causes (no SRP suite in common, client certificate missing or rejected), or log the inner exception's message. The FTP data connection and the XMPP STARTTLS lines repeat themselves in the same way, and `ServingEngineTests.Tls.cs` lines 87 and 165 assert the repeated text.

The book leaves these four recipes as they are, so they show as broken until a release says the reason again.