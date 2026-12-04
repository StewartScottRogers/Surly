<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: https-fall-back-when-http3-is-missing-from-an-agent
Verdict: accept with fixes
Checked against the p23 pins (Surl v0.1.16 d865bc0e1, Curl v0.4.0-preview.8 e3ec942795; surl-mcp 0.1.16, curl-mcp 0.4.0.0, dotnet 11.0.100, ModelContextProtocol.Core 2.4.0) on windows, 2026-12-03: after the fixes below, lint 0 findings, verify verified (5 pass; `insisting-times-out` is for Linux and macOS and was skipped, so not checked here), build --only clean.

## Findings
1. The load fix is sound. In the `swallowed` modes one drawn port number serves both servers, a refusal draws again, and the program no longer carries on without the listener. All five claims in `recipe.yml` that run on Windows still hold. The Windows UDP reservation the Discussion mentions has no case, since it is a property of the machine; `netsh int ipv4 show excludedportrange protocol=udp` on this one shows blocks (63758 to 65065, with a few gaps) that the TCP exclusion list does not contain. I ran the key once and did not repeat the author's ten runs under load, nor steer a run into a reserved block.
2. Fixed (rubric 9): TFTP and HTTPS were never spelled out; HTTP/3 and UDP were spelled out in the Discussion although the Problem uses them first. All four are now expanded at first use.
3. Fixed (rubric 6): `-s` is in the command and the Discussion did not say what it does here. It does now.
4. Fixed (rubric 4): "`curl`'s default of 300 seconds" had no case and no citation that states the number. The Discussion now says the default connect timeout is minutes rather than seconds. That too is a statement about `curl`'s default which no case here waits out.
5. Fixed: when no draw works, `fallback.cs` blamed the port ("no port number was free on both TCP and UDP"), but any `start_server` tool error leads there, a bad certificate argument included. The message now says "could not start both servers on one port number in 20 tries". It still does not print the tool's own error text.

No case was added or changed.
