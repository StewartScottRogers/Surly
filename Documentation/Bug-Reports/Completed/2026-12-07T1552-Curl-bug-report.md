# Curl bug report, 2026-12-07 15:52

From the Surly book's re-pin to Curl **v0.4.0-preview.14** (tag commit `f8ade754cd`), against Surl v0.1.17. The book's CI ran all 1,000 recipes on Windows, Linux and macOS (run 47924588206, branch `verify-run/curl-preview-14`): 15 recipes broke on all three platforms, every other recipe passed. The same recipes passed on v0.4.0-preview.13 (run 47916419196). The repro below was run locally on Windows against the nuget.org packages, preview.13 and preview.14 side by side, before this report was written.

| # | What | Platforms | Severity | Kind |
|---|---|---|---|---|
| 1 | `CurlClient` requests to `s3://`, `gs://`, `az://` and `oci://` fail before connecting with `NotBuiltIn (4)`: "does not support -A/--user-agent" | all | High: every Curl.Api request over the object-store and registry schemes fails, with default options | Regression |

## 1. Curl.Api sends a user agent the signed schemes refuse

A `CurlRequest` built with nothing but a URL, a `ConnectTo` and a login now fails on `s3://`, `gs://`, `az://` and `oci://` with code 4 and the message `<scheme>:// does not support -A/--user-agent; it signs its own request and sends no conditional, cookie, user-agent or referer header`. No option in the program sets a user agent, so the client is adding one itself, and the check for these schemes then refuses it. On preview.13 the same requests reached the network (or failed on their own inputs). The likeliest suspect is a change in preview.14 that gives every transfer a default `User-Agent`; not confirmed in the source.

Repro: save as `ua.cs`, then `dotnet run ua.cs`. Nothing listens on port 9; that is on purpose, so the error shows whether the request got as far as connecting.

```csharp
#:package Surly.Curl.Api@0.4.0-preview.14

using Curl.Api;
using Curl.Api.Errors;

await using CurlClient client = CurlClient.Create();
foreach (string url in new[] { "s3://photos/hello.txt", "gs://photos/hello.txt", "az://photos/hello.txt", "oci://127.0.0.1:9/v2/" })
{
    var request = new CurlRequest(HttpMethod.Get, url)
    {
        Network = new CurlNetworkOptions { ConnectTo = ["::127.0.0.1:9"] },
        Authentication = new CurlAuthenticationOptions { UserName = "AKIAIOSFODNN7EXAMPLE", Password = "s3cret" },
    };
    try
    {
        CurlResponse response = await client.SendAsync(request, CancellationToken.None);
        Console.WriteLine($"{url}: {response.StatusCode}");
    }
    catch (CurlException failure)
    {
        Console.WriteLine($"{url}: {(int)failure.Code} {failure.Code}: {failure.Message}");
    }
}
```

Observed on preview.14:

```
s3://photos/hello.txt: 4 NotBuiltIn: s3:// does not support -A/--user-agent; it signs its own request and sends no conditional, cookie, user-agent or referer header
gs://photos/hello.txt: 4 NotBuiltIn: gs:// does not support -A/--user-agent; it signs its own request and sends no conditional, cookie, user-agent or referer header
az://photos/hello.txt: 4 NotBuiltIn: az:// does not support -A/--user-agent; it signs its own request and sends no conditional, cookie, user-agent or referer header
oci://127.0.0.1:9/v2/: 4 NotBuiltIn: oci:// does not support -A/--user-agent; it signs its own request and sends no conditional, cookie, user-agent or referer header
```

Expected, as on preview.13 (change only the `#:package` line to `0.4.0-preview.13`):

```
s3://photos/hello.txt: 7 CouldntConnect: Failed to connect to photos.s3.us-east-1.amazonaws.com:443 via 127.0.0.1:9 after 141 ms: Could not connect to server
gs://photos/hello.txt: 7 CouldntConnect: Failed to connect to storage.googleapis.com:443 via 127.0.0.1:9 after 2 ms: Could not connect to server
az://photos/hello.txt: 67 LoginDenied: The account key is not base64.
oci://127.0.0.1:9/v2/: 3 UrlMalformat: The oci:// URL's path is not a repository name followed by :tag or @digest.
```

The console `curl` and the Curl.Mcp agent recipes are not affected: every console and agent recipe over these schemes passed on preview.14. Only Curl.Api (C#) programs broke.

Book recipes that broke on all three platforms (13 print the message above; `oci-push-and-pull-through-a-test-registry-in-csharp` and `s3-sync-a-folder-to-a-bucket-in-csharp` exit 134 with no output, very likely the same exception left uncaught):

az-list-a-container-in-csharp, ftp-copy-a-report-from-ftp-to-s3-in-csharp, gs-read-a-gcs-object-as-a-file-in-csharp, gs-sign-with-an-hmac-key-in-csharp, http-move-uploads-to-s3-in-csharp, oci-check-a-pushed-image-manifest, oci-push-and-pull-through-a-test-registry-in-csharp, s3-list-a-bucket-in-csharp, s3-map-a-bucket-to-a-folder-in-csharp, s3-refuse-a-request-from-a-skewed-clock, s3-serve-a-plain-http-endpoint-in-csharp, s3-sign-a-run-of-s3-requests-in-csharp, s3-sync-a-folder-to-a-bucket-in-csharp, s3-tell-the-refusals-apart-in-csharp, surl-recover-a-pipeline-from-a-midway-fault-in-csharp.

The book stays pinned to preview.13 until a release fixes this. BL-6543 (connection reuse) itself is confirmed fixed in preview.14.

## Resolved

Fixed as BL-6547: `s3`, `gs`, `az` and `oci` requests go through without their own user agent or cookies (Curl c92693801a, Curl ADR-1557, in v0.4.0-preview.15). Checked 2026-12-12; the book verifies on v0.4.0-preview.22 (CI run 48991713537).
