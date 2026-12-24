<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: masque-serve-a-masque-proxy-in-csharp

Verdict: writer's check only

Checked against surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows, by the writer. Linux and macOS were not run. An independent review is owed.

- The login is tested with `HttpClient`, since `Curl.Api`'s `masque` option sends none in this release. The recipe says so.
