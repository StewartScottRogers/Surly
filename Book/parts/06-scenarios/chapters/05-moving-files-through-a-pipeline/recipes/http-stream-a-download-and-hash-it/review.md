<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-stream-a-download-and-hash-it

Verdict: accept with fixes

Checked against Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 (pins in `.rel/p23`), dotnet 11.0.100, windows, 2026-12-05: after the fixes, `lint.py` 0 findings, `verify.py` verified (2 of 2 cases pass), `build.py --only` rendered the page. Also run outside the recipe: copies of the program with extra measurements, and `surl --fault "drop;after-bytes=1000000"` with `curl`.

## Findings

All fixed by the reviewer. No case was added or changed.

1. Fixed (rubric 4, 5): the Problem says the file is never held whole in memory, but the program measured the heap only before the download and after it, with forced collections, which a client that buffered the whole body and then released it would also pass. `stream-and-hash.cs` now also collects and reads the heap at each mebibyte while the transfer runs, and reports the largest growth; the expected output is unchanged and both cases pass. A probe on windows, with the reader also slowed, read about 640 KB of growth mid-download.
2. Fixed (rubric 5): "memory holds one 80 KiB block" left out what the client buffers. The Discussion now says the program holds one block, and states exactly when the heap was measured and what it read.
3. Fixed (rubric 4): "added after the warm-up so the warm-up is not dropped" was wrong: the warm-up is 6 bytes, far under 1,000,000, and a probe with the fault added before it passed the warm-up. "Drops every new connection" is reworded to what a connection opened after the fault does.
4. Fixed (rubric 5): the macOS hang has no case on the current pins and was seen on an earlier build; the text now says so. "No later step ever sees a file that was not checked" is narrowed to this download never appearing as `big.bin` unchecked.
5. Fixed (rubric 1, 3): `Timeout` limits the whole transfer, so a reader with large files must size it; added. Also added that `server.Files.ReadAsync` reads the server's whole file, and that a server in another process needs a published checksum instead.
6. Fixed (rubric 6): `ListenUrls` and the meaning of exit codes 0 and 1 were not in the Discussion.
7. Fixed (rubric 9): SHA-256, MiB and KiB are spelled out on first use in the Discussion or Solution.

## Not changed

- The `surl --fault` equivalence was confirmed by hand (`surl` reported the drop after 1,000,000 bytes, `curl` exited 56); `curl --max-time 15` rests on the `CurlClientOptions.Timeout` documentation (`CURLOPT_TIMEOUT_MS`). Neither is a case in this C# recipe.
- Only windows was verified in this review.
