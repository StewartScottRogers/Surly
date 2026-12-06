<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: http-download-many-files-in-parallel

Verdict: send back

Checked against the `.rel/p26` pins (surl 0.1.16, release v0.1.16; curl 8.23.0, Curl v0.4.0-preview.11), Windows x64, 2026-12-05: after the fixes below, lint reports 0 findings, 6 of 6 cases pass in `verify.py`, and `build.py` completes. Extra probes with the same pins ran in a temporary folder.

## Findings

Items 1 and 2 are why it goes back. Both are in the claim text of existing cases, which a reviewer must not change. Both claims appear in `recipe.yml`, and a port or an index reader would take them as fact.

1. Truth, rubric 4 and 12: the `solution` claim says curl fetches the files "in groups of eight". The command is `--parallel-max 6`, so no more than six transfers are in flight, and nothing measures any grouping. To satisfy: remove the phrase, for example "curl fetches all fifty files, no more than six at a time, each 200 with all 100000 bytes, and exits 0".
2. Truth: the `default-is-over-the-limit` claim says surl's 503 has "an empty body". It does not. The response has `Content-Length: 24` and the body `503 Service Unavailable`. The case prints `503 0` only because `-f` discards that body. To satisfy: reword, for example "surl answers the connections past eight 503 Service Unavailable; with -f curl saves nothing for them and exits 22". `http-download-many-files-in-parallel-from-an-agent` and the C# sibling were not reviewed for the same wording beyond a search of the agent recipe's claims, which showed no "empty body".
3. Truth, minor, left as is: "By default it runs up to 50 at once" and "the default is 100" (connections per address) have no case. The second matches Surl's documentation. No case measures either number. In one probe of the uncapped command, 9 transfers got 200 and 41 got 503.
4. Truth, minor: eight probe runs at `--parallel-max 8` returned 200 for all 400 transfers on this machine. The case for a cap of 6 rests on the earlier macOS CI (continuous integration) observation, which no case reproduces. The prose now says so.
5. Record: the `verified.yml` and generated "Verified against" line found at the start of this run named curl 8.22.0, not the pinned 8.23.0. A curl 8.22.0 is also installed on this machine, so the earlier run probably used it. This run's `verify.py` rewrote `verified.yml` with 8.23.0, and the build regenerated the line. To satisfy in future: source the pins' `env.sh` before verifying.
6. Fitness, reader and machine: otherwise sound. The Problem is decidable from the index, the cap answers it, and `--retry` is clearly marked as the fallback.

## Fixes made by this review

* Added a case, `refusal-has-a-body` (it was missing): without `-f`, a refused transfer prints `503 24`. No existing case was changed.
* Discussion: replaced "an empty body" with the 24-byte body.
* Discussion: replaced "It does not loosen anything", where "It" read as the delay fault. The sentence now says why the limit refuses and that a larger `--max-connections-per-address` would let more connections in (rubric 7).
* Discussion: "Capping at exactly eight is not quite enough" was stated as fact with no case. It is now reported as one macOS run that no case checks (rubric 5).
* Discussion: "success with files missing" now says that some saved files hold the server's error text instead of the data.
* Spelled out POSIX and URL on first use (rubric 9).
