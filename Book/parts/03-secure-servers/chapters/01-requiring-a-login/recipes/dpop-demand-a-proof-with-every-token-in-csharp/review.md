<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: dpop-demand-a-proof-with-every-token-in-csharp

Verdict: ready for an independent review. This is the writer's own check, not that review.

Checked against surl 0.4.0-preview.32 (0e5e7df753) and curl 0.4.0-preview.31 (1aacee858f), Windows only: 6 of 6 cases pass, twice; lint clean; the generated Solution read.

1. CurlResponse.Headers is empty with the dpop option (Curl fault, reported), so the program prints the status and reads the reason from the server.
