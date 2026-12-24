<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: privacy-pass-require-a-token-for-a-path

Verdict: ready for an independent review. This is the writer's own check, not that review.

Checked against surl 0.4.0-preview.32 (0e5e7df753) and curl 0.4.0-preview.31 (1aacee858f), Windows only: 10 of 10 cases pass, twice; lint clean; the generated Solution read.

1. --allow-anonymous is needed for curl to ask the issuer; the refusal without it and the two-server form that keeps it off the origin are cases.
2. Token type 1 is left out: the pinned curl exits 8 on it when given the issuer origin (BL-7080, fixed later).
3. The Git Bash note comes from a probe, not a case.
