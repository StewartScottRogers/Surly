<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: tftp-check-a-device-fetched-its-config-from-an-agent
Verdict: accept with fixes

Checked on 2026-12-04 against Book/REVIEW.md, with the pins in .rel/p23 (surl-mcp 0.1.16 from Surl release v0.1.16, curl-mcp 0.4.0-preview.8, dotnet 11.0.100, ModelContextProtocol.Core 2.4.0): after the fixes, 8 of 8 cases pass on windows and lint.py reports 0 findings. build.py was not run, so the generated blocks and the rendered page were not checked after the fixes.

## Findings

1. Fixed, case added: the Discussion said the agent passes over an exchange that read another file and waits for the next, and no case showed it. Added case `after-another-file` to recipe.yml and its `after-another` argument to check-fetch.cs. The existing cases are unchanged.
2. Fixed: check-fetch.cs counted every data packet sent, so a block sent again after a lost datagram would have inflated the byte and block counts. It now counts each block number once. No case forces a retransmission, and the Discussion makes no claim about one.
3. Fixed: a read request answered with neither an error nor a data packet would have crashed check-fetch.cs on an empty list. It now prints `asked for, no data sent` and exits 1. No case forces this, and the Discussion makes no claim about it.
4. Fixed: the Discussion did not say what the check's exit codes mean. Added the sentence.
5. Fixed: RFC was not spelled out. Expanded at its first use in the Discussion.
