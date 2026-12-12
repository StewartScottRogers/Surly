# Curl bug report, 2026-12-11 17:20

Found while writing the book's batch-18 C# recipes (ADR-0023) against **Curl.Api 0.4.0-preview.19** from nuget.org (Curl 9ed47f879c), win-x64, the first release with `CurlRequest.ExtensionOptions` (BL-6724, BL-6726). Each was probed by two factory lanes in file-based apps; the console twin of every recipe verifies with the same pins, so the command line is fine in each case. The author's standing decision is to file Curl faults (2026-12-10). Earlier reports this batch: 2026-12-10T2315, 2026-12-11T0530, 2026-12-11T0920.

| # | Extension option | Finding | Severity |
|---|---|---|---|
| 1 | `resumable-upload` | A resumed upload throws `IOException: necessary data rewind wasn't possible`: the request body stream can only move back to 0 | High: the feature cannot resume through Curl.Api, which is its point |
| 2 | `ratelimit-pace` | Accepted, but nothing is paced: requests go out at once and get `429` | High: the option is silently a no-op |
| 3 | `structured-fields` | Accepted, but the typed fields come back nowhere: not on `CurlResponse`, `TransferInfo` or through `Debug` | Normal: the hook runs with no way to read its result |
| 4 | `--log-level`, `--log-file` | Curl.Api has no way to turn on curl's own diagnostic log | Normal: a request for a member |
| 5 | `openapi` | Refused on a request (by design, ADR-1625); Curl.Api has no other way to run an OpenAPI operation | Request |
| 6 | `http-file` | Refused on a request (by design, ADR-1625); Curl.Api has no other way to run a `.http` file | Request |

## 1. `resumable-upload`: a resumption cannot rewind the body

`ExtensionOptions = [new("resumable-upload", null)]` starts the upload. When the connection breaks after the first `PATCH` (the stand-in keeps 40 of 110 bytes), the resumption throws from `CurlClient.SendAsync` instead of sending a `HEAD` and a `PATCH` from offset 40:

```
System.IO.IOException: necessary data rewind wasn't possible
   at CallbackReadStream.MoveTo
   at set_Position
   at Curl.Extension.ResumableUpload.Transfer.UploadRemainderStream..ctor
   at ResumableUploadSession.SendAsync
   at ResumableUploadFlow.ResumeAsync
```

The same with a `byte[]` body, `CurlContent.FromStream(MemoryStream, length)` and `CurlContent.FromStream(File.OpenRead(...))`. `CallbackReadStream`, which Curl.Api wraps every `CurlRequest.Body` in, can move back only to position 0. Repro: the book's `resumable-upload-resume-a-broken-upload` stand-in (`upload-server.py`), then

```csharp
#:package Surly.Curl.Api@0.4.0-preview.19
var request = new CurlRequest(HttpMethod.Put, "http://127.0.0.1:<port>/tus/report.txt")
{
    Body = File.ReadAllBytes("report.txt"),
    ExtensionOptions = [new("resumable-upload", null)],
};
await CurlClient.Create().SendAsync(request);
```

Expected: the resumption seeks the body to the server's offset (a seekable source can; a non-seekable one could be buffered or refused up front with a clear message), as the console does.

## 2. `ratelimit-pace`: accepted and ignored

Against an in-process API that allows 2 requests per 3-second window and answers `RateLimit-Policy: "default";q=2;w=3` and, once the quota is used, `RateLimit: "default";r=0;t=3`, three requests with `ExtensionOptions = [new("ratelimit-pace", null)]` on one `CurlClient` give `200`, `200`, `429`, the third under 1 s after the first: the same as without the option. Also the same with no `t`, with a client per request, and with the three sent together through `Task.WhenAll`. The console's `--ratelimit-pace` waits and gets `200` three times.

Expected: `SendAsync` holds a request to an origin whose last answer used up the quota until the window resets, as the command line does; or, if the hold cannot outlive one request in Curl.Api, the option is refused with that reason rather than accepted.

## 3. `structured-fields`: no way to read the typed result

`ExtensionOptions = [new("structured-fields", null)]` is accepted (status 200) against a server sending `Cache-Status: ExampleCache; hit; ttl=30` and `Priority: u=1, i`. But `CurlRequest.Debug` hears only the usual `Text`, `HeaderOut`, `HeaderIn` and `DataIn` pieces, with no `* Structured field` line, and neither `CurlResponse` (`StatusCode`, `ReasonPhrase`, `Version`, `Headers`, `Trailers`, `Info`, `Body`) nor `TransferInfo` has a member for the hook's output. Asked: the typed text on the response (a property, or the hook's `-w` values), and the hook's `-v` info lines through `Debug`.

## 4. No member for the diagnostic log

`ExtensionOptions` with `log-level` or `log-file` throws `CurlException` 2 `FailedInit`, "option --log-level: is unknown": they are core options, not extension options, and no `CurlRequest` or `CurlClient` member sets them. `CurlRequest.Debug` is the `-v` trace (CURLOPT_DEBUGFUNCTION), a different feature. Asked: for example `CurlRequest.LogLevel` and `LogFile`, or a `CurlClient.Create` parameter, writing the lines the console writes.

## 5 and 6. No way to run `--openapi` or `--http-file` from C#

Both are refused on a request, as ADR-1625 says: "option --openapi: rewrites the command line and cannot be set on a request" (and the same for `--http-file`). They are argument expanders, not transfer hooks. That leaves a C# program no way to use either feature; building each request by hand would test the program's own parser, not curl's. Asked, if Curl wants these in Curl.Api: for example `CurlRequest.FromOpenApi(description, operationId, server, parameters)` and `CurlRequest.FromHttpFile(path, environment)` returning the requests the console would send, with the console's refusals as exceptions. If not, a line in the Curl.Api docs saying so lets the book say it too.

Book tasks that wait on these, parked: 0449 (1), 0452 (2), 0437 (3), 0465 (4), 0440 (5), 0445 (6).

## Filed

2026-12-11, by the Curl session, as four tasks, all being worked; they go in the next preview (likely v0.4.0-preview.20):

- **BL-6731 (High, item 1):** resumable-upload seeks the request body to the server's offset; a body that cannot seek is buffered or refused up front.
- **BL-6732 (High, item 2):** ratelimit-pace keeps its state as long as the `CurlClient`, so later requests are held; if that cannot work, the option is refused rather than ignored.
- **BL-6733 (items 3 and 4):** extension hooks' `-v` lines reach `CurlRequest.Debug`, a general extension-results member goes on the response, and `CurlRequest` gets members for `--log-level` and `--log-file`.
- **BL-6734 (items 5 and 6):** `CurlRequest.FromOpenApi(...)` and `CurlRequest.FromHttpFile(...)` return the requests the console would send, with the console's refusals as `CurlException`s.

Update, 2026-12-11 evening: BL-6732 (Curl ADR-1629, pacing shared per `CurlClient`) and BL-6734 (Curl ADR-1630, `FromOpenApi` and `FromHttpFile`) are done; BL-6731 and BL-6733 are in progress. All go in the next preview.
