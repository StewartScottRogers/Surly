<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ssh-jump-forward-to-an-inside-server

Writer's own check against Book/REVIEW.md. An independent review is still to come.

Checked: surl 0.4.0-preview.32 (Surl 0e5e7df753) and curl 0.4.0-preview.31 (Curl 1aacee858f), Windows only; Linux and macOS are for CI.

1. 9 of 9 cases pass, twice in a row; lint clean.
2. The planned task said 'to the inside servers you name and to no others'. surl always forwards to its own machine's loopback once forwarding is on, so the Problem and Discussion say that instead.
3. Not shown: a fetch that succeeds from a listed server on another machine; one test machine has none. The reason code (1 not tried, 2 tried) is the evidence that the list is used.
