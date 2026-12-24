<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: oauth2-refresh-an-expired-token-in-csharp

Verdict: ready for an independent review. This is the writer's own check, not that review.

Checked against surl 0.4.0-preview.32 (0e5e7df753) and curl 0.4.0-preview.31 (1aacee858f), Windows only: 6 of 6 cases pass, twice; lint clean; the generated Solution read.

1. The server clock moves, the client clock does not; the Discussion says so and wrong-clock shows the cost.
2. The redirect port is picked free and released before curl takes it; another program could take it between.
