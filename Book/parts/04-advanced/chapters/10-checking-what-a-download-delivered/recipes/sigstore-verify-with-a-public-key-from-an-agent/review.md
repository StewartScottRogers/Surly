<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: sigstore-verify-with-a-public-key-from-an-agent
Verdict: accept. An independent review, by a reviewer who did not write the recipe.
Checked against surl and surl-mcp 0.4.0-preview.32, curl, Curl.Api and curl-mcp 0.4.0-preview.31, 2026-12-24, Windows only, after the fixes below: 5 cases pass.
## Findings
1. Fixed: 'after a refusal nothing is on disk under that name' is untrue when an earlier copy is there. The text now says so and tells the agent to go by exitCode.
2. Fixed: one paragraph was over 60 words and is now two.
