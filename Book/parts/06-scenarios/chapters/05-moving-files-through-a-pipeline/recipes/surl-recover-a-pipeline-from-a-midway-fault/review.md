<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: surl-recover-a-pipeline-from-a-midway-fault
Verdict: send back
Checked against Book/REVIEW.md, with the pins in .rel/p23 (surl 0.1.16, Surl release v0.1.16; curl 8.22.0, Curl release v0.4.0-preview.8) on windows, 2026-12-05: lint 0 findings; verify.py passed the 9 original cases, then all 12 after the additions below; the printed Solution, run on a fresh server, failed.

## Findings

### For the author

1. The Solution does not work as printed (rubric 1 and 4). Run from the generated run.sh on a fresh `surl`, with only the ports changed and `SURLY_CURL` as `curl`, the Solution command prints `/2026-11-26.csv 8 1` and exits 8. The page shows `/2026-11-26.csv 0 1`. The rule has `times=3`, so both the first try and the one retry are cut (surl.log: two cuts by rule f1, Exchanges 4 and 5). The `solution` case passes only because `cut-without-retry` and `retry-alone-is-not-enough` have already used two of the three cuts on the shared server. The Problem also asks for the connection to be dropped once.
   To satisfy: the Solution's own `surl` command and `curl` command, on a fresh server with no earlier case, must print `0 1` and exit 0. For example, give the solution a server whose rule has `times=1`, and show the as-first-written and `--retry`-alone failures against their own server or rule. Then bring the Discussion ("three times in all", "Over the three runs"), the `three-cuts` and `first-two-once` cases and the `servers` comment into line. Check the run.sh on a fresh server, not only verify.py.
2. The S3 transfer has no `-f` (rubric 1 and 3). The HTTPS step has it, so by `curl`'s documented behaviour an error status from the S3 step, such as a refused signature, would leave that transfer at exit 0 and the pipeline would report success. No case covers this.
   To satisfy: add `-f` to the third transfer in the Solution and the runs it is compared with, or add a case and a sentence showing why it is not needed.
3. `--allow-uploads` is explained only as "lets them write" (rubric 7). The Discussion does not say that writes are otherwise refused, or why.
   To satisfy: one sentence saying so, with a refusal case or a citation.
4. The case `fail-early-stops` cannot fail for the reason it claims. The shell reads its command as `(curl ... || test ...) && echo`, so if `curl` carried on and exited 0, "no staging copy" would still print, and `curl: (9)` would still be on standard error. The two cases added in findings 6 and 7 cover the gap. The existing case is unchanged.
   To satisfy: assert exit 9 from the `curl` command directly, or fold in the check from `fail-early-leaves-no-staging`.

### Fixed by the reviewer

5. Added case `first-two-landed`: the claim that the pipeline as first written stores the inbox and staging copies had no check of either file.
6. Added case `fail-early-leaves-no-staging`: checks on its own that the `--fail-early` run left no staging copy.
7. Added case `without-fail-early-goes-on`: "rather than go on to the next" had no case. Without `--fail-early` the HTTPS step stores its copy and the command exits 0 despite the FTP exit 9. Added one sentence to the Discussion saying so.
8. Spelled out HTTP Secure (HTTPS), Transmission Control Protocol (TCP) and identifier (ID) at first use (rubric 9).
9. Cited `aws-s3-api` for "a put replaces the object whole" (rubric 5).

### Not checked

10. The `-in-csharp` and `-from-an-agent` recipes of the same task were not read. If they share one fault counter across cases, finding 1 may apply to them too.
11. build.py was not run, so the built HTML page was not looked at.
