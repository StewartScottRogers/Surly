<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: tftp-check-a-device-fetched-its-config-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md, the console twin tftp-check-a-device-fetched-its-config, and a run of `verify.py` on windows, 2026-12-04, with dotnet 11.0.100, Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 (`.rel/p23`): after the fixes below, lint has 0 findings, 8 of 8 cases pass and `build.py` succeeds.

## Findings

1. Fixed: the check counted a resent data packet twice. A probe that acknowledged block 1 only after the server sent it again was reported as "54 bytes in 2 data blocks". `check-fetch.cs` now counts each block number once (`DistinctBy`), and the Discussion says so.
2. Added a missing case, `resent-block-counted-once`, for finding 1, with a `late-ack` branch in `check-fetch.cs` (a device on a bare socket), its header comment line, and the `System.Net` and `System.Net.Sockets` usings. The seven existing cases are unchanged.
3. Fixed: "RFC" was not spelled out in this recipe (rubric 9). It is now, at its first use in prose.
4. Fixed: "has no exchange at all" said more than the `never-fetched` case shows. It now says the file matches no recorded exchange.
5. Fixed: added the console twin's warning that a real device cannot reach `127.0.0.1`, so `ListenUrls` needs an address the device can reach. No case covers this.
6. Not changed: no case covers a read the device never finishes, which the check should not count. The console twin has one (`unfinished-read-not-counted`); this Discussion makes no claim about it.
7. Not changed: the check takes the last finished read of the file, so an earlier read in the same server still satisfies it while a later one is unfinished. Each case starts its own server, so no case is affected.
8. Not changed: any TFTP error packet is reported as "not on the server", followed by its error number. Only error 1 is tested.
