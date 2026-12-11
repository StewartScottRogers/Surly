# Write the recipe sse-read-a-server-sent-events-stream-in-csharp
key: write-sse-read-a-server-sent-events-stream-in-csharp
kind: recipe
recipe: sse-read-a-server-sent-events-stream-in-csharp
depends: [write-sse-read-a-server-sent-events-stream]
status: done
## Why
ADR-0023: every protocol has at least one triplet of recipes. `sse` is a curl feature with no URL scheme (`curl --extended-help`) and had none, so `Book/editorial/plan.yml` plans this row in batch-18 (triplet `sse-read-a-server-sent-events-stream`). The surface is C# (Surl.Api, Curl.Api or Libcurl, as a file-based app with MSTest where it tests). It is the csharp twin of `sse-read-a-server-sent-events-stream` (written first): the same task and the same server setup where they fit, linked from See Also both ways.

Title: Reading a Server-Sent Events Stream in C#
Place: `Book/parts/05-new-protocols/chapters/03-remote-calls-and-streams/recipes/sse-read-a-server-sent-events-stream-in-csharp/`
Task, from the reader's side: Your C# test reads a Server-Sent Events stream through Curl.Api and checks no event is lost when the connection drops and reconnects.

Surl may have no server for this feature. Where it has none, use what the pinned programs do give (Surl.Api response overrides or a custom server in process, a surl option, a file the recipe makes) and say so in the recipe; never claim a behaviour no case proves. If nothing honest is possible, park with the question in the inbox. A server Surl lacks is not a question for the inbox (the author, 2026-12-10): add a row for it (request, this recipe, date) to the one growing Surl request, `Documentation/Bug-Reports/2026-12-10T2320-Surl-bug-report.md`, unless it is already there. A Curl fault is still written in the inbox for the planner to file.
## Acceptance
- [x] `python3 Book/build/plan.py scaffold sse-read-a-server-sent-events-stream-in-csharp` made the folder; the recipe is written in it as `Book/AI.md` and the writer guide say
- [x] The recipe names `sse` in `protocols`, and its steps use the feature's curl options for real (ADR-0023 item 4; the options are in `Book/references/protocols.yml`)
- [x] Every claim is a case in `recipe.yml`; `verify.py sse-read-a-server-sent-events-stream-in-csharp` was run against the pinned programs (source `.rel/p33/env.sh`) and its result recorded here, whatever it is
- [x] If the programs do not do what the task needs, the recipe is not bent to fit: the Log says what was found, and the question is in `Factory/Decisions-Inbox.md`
- [x] `lint.py sse-read-a-server-sent-events-stream-in-csharp` and `build.py --only sse-read-a-server-sent-events-stream-in-csharp` clean; the plan row's status is `drafted`
- [x] Its line is in `Factory/Decisions-Inbox.md` for the author's accept (Policy/Done.md)
## Log
- 2026-12-10 planner (interactive, at the author's "start a factory shift"): written from plan.yml batch-18.
- 2026-12-11 05:06 lane-2: started as author
- 2026-12-11 lane-2 (author): scaffolded with `plan.py scaffold` (which set the plan row to `drafted`); wrote `recipe.yml`, `read-the-stream.cs` (an MSTest class, `#:sdk MSTest.Sdk@4.5.3`, Surl.Api 0.1.18, Curl.Api 0.4.0-preview.17) and `recipe.adoc`; removed the template's `program.cs`. Found: Curl.Api has no `--sse` setting (its one extension record is `CurlDnsOptions`; the ServerSentEvents extension types are not public), so the test's `EventStreamReader` reads each connection through `CurlClient.SendAsync`, parses events and reconnects with `Last-Event-ID` itself; `--sse` is used for real in the case `curl-with-sse`, which starts the curl program against the same stand-in. surl has no event server (`surl` serves `.sse` and similar as application/octet-stream, `.txt` as text/plain; Surl.Api `SurlFault` gives error replies only), so the stream comes from `StandInEventServer`, a `TcpListener` in the test file; Surl request row 12 already asked for it, and this recipe was added to that row. Also found: `Process.Start("curl")` on Windows runs System32's curl first (exit 2, `--sse` unknown); the test looks curl up on PATH with PATHEXT. Default taken: written rather than parked as 0438 to 0443 were, because the subject is the app's own reader and `--sse` runs for real; marked decision-pending, question in `Factory/Decisions-Inbox.md` with the Curl.Api fault for the planner. Default taken: tier new-protocols and chapter 03-remote-calls-and-streams, as the plan row says. `verify.py sse-read-a-server-sent-events-stream-in-csharp` with `.rel/p33/env.sh`: verified (5 of 5 cases, Windows only). `lint.py`: 1 finding, the forward reference to `sse-read-a-server-sent-events-stream-from-an-agent` (allowed). `build.py --only`: clean. Inbox line written for the author's accept.
- 2026-12-11 05:12 lane-2: verify sse-read-a-server-sent-events-stream-in-csharp: exit 0: sse-read-a-server-sent-events-stream-in-csharp: verified
- 2026-12-11 05:13 lane-2: review of sse-read-a-server-sent-events-stream-in-csharp: a separate reviewer run started
- 2026-12-11 05:14 lane-2: review of sse-read-a-server-sent-events-stream-in-csharp: the reviewer run ended after 1 min, exit 0
- 2026-12-11 05:14 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 05:14 lane-2: verify sse-read-a-server-sent-events-stream-in-csharp: exit 0: sse-read-a-server-sent-events-stream-in-csharp: verified
- 2026-12-11 05:14 lane-2: gates passed; done
