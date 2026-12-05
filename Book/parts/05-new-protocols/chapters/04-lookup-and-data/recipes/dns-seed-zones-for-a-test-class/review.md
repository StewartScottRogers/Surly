<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dns-seed-zones-for-a-test-class

Verdict: accept with fixes

Checked against recipe.yml, recipe.adoc, verified.yml, zone-fixture.cs, the Book/REVIEW.md rubric, the Surly.Surl.Api 0.1.16 README and XML documentation, and `surl --help dns`; `verify.py` with the .rel/p23 pins (Surl v0.1.16, Curl v0.4.0-preview.8) on windows, 2026-12-05: verified, 4 of 4 cases.

## Findings

1. Fixed: URL, UDP, TCP, SOA, NS and API were not spelled out on first use.
2. Fixed: "served over UDP and TCP" now says "by default" (`--dns-transport` defaults to udp,tcp). The citation carries this; no case looks a name up over TCP.
3. Fixed: "A fixture that resets must seed again" was too broad. A zone given in `SurlServerOptions.DnsZones` survives `ResetAsync`. The sentence now covers a fixture that seeds with `AddZoneAsync`.
4. Fixed: removed "which points at the test before it and not at the code". No case shows that a failed baseline check rules out the code.
5. Fixed: the Discussion did not say what the exit codes mean (AI.md, "To add a recipe", step 4). Added two sentences.
6. For the author, not changed: the package offers a second way to the same end. Seed the class's zone through `SurlServerOptions.DnsZones` and call `ResetAsync` before each test; by the package README, zones added while serving are dropped and the start-time zone stays, with no snapshot to keep. The Problem asks for snapshot and restore, so the Solution answers it as stated. A sentence and a case for the option would suit a later revision. No case was added here.
7. Noted, not changed: the program returns 0 from the solution and `twice` runs even if a baseline comparison prints False. The expected stdout catches that, so the cases are sound, but a reader copying the program into a test should assert on the comparison, not the exit code.
