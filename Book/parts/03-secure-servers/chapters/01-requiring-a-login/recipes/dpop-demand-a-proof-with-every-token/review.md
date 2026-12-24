<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dpop-demand-a-proof-with-every-token

Verdict: ready for an independent review. This is the writer's own check, not that review.

Checked against surl 0.4.0-preview.32 (0e5e7df753) and curl 0.4.0-preview.31 (1aacee858f), Windows only: 14 of 14 cases pass, twice; lint clean; the generated Solution read.

1. A token issuer with no account serves a request with no token; the Solution has an account and --auth bearer for that, and a case shows it.
2. PS256 is offered by surl but curl cannot send it; no case claims it.
