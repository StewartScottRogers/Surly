<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-refresh-an-expired-token-from-an-agent

Verdict: ready for an independent review. This is the writer's own check, not that review.

Checked against surl 0.4.0-preview.32 (0e5e7df753) and curl 0.4.0-preview.31 (1aacee858f), Windows only: 4 of 4 cases pass, twice; lint clean; the generated Solution read.

1. Uses the device flow: curl-mcp shows the sign-in line only after curl ends, so PKCE cannot be approved by an agent.
2. The deleted and written events are checked without their order.
