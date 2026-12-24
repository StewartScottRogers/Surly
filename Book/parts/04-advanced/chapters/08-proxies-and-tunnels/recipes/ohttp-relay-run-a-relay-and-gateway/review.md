<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ohttp-relay-run-a-relay-and-gateway

Verdict: writer's check only

Checked against surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows, by the writer. Linux and macOS were not run. An independent review is owed.

- Every claim in the Discussion about these programs has a case, except the two cited to RFC 9458 and `--proxy-allow-origin`, which is cited to the Surl README.
- The case for a gateway outside loopback shows 502; that it is the origin rule and not a missing route is Surl's documentation, not proved here.
- The Git Bash note comes from probing: without `MSYS_NO_PATHCONV=1` surl refused `/gateway`, exit 2. No case can show it, since verify runs through cmd.
- Two gateways serve no files, since two surl processes cannot share one `--directory`; their answers are sealed 404s.
