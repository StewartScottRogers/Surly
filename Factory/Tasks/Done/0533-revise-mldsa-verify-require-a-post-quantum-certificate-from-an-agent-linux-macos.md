# Revise mldsa-verify-require-a-post-quantum-certificate-from-an-agent: pass on Linux and macOS
key: revise-mldsa-verify-require-a-post-quantum-certificate-from-an-agent-linux-macos
kind: revision
recipe: mldsa-verify-require-a-post-quantum-certificate-from-an-agent
depends: [revise-mldsa-verify-require-a-post-quantum-certificate-linux-macos]
status: done
## Why
In CI run 48896643225 (branch `verify-run/curl-preview-19`), the first runs of this batch-18 recipe on all three platforms, it breaks outside Windows. On Linux, case `forged-signature-refused` gets the message `the issuer of certificate 0 is not in the server's chain`. Revise after the console twin (task 0532). A Windows lane cannot run it there: read the failing jobs' logs (`gh run view 48896643225 --log-failed`, or `gh api repos/StewartScottRogers/Surly/actions/jobs/<job id>/logs`) for the whole output, and change the recipe so its claims hold on all three platforms, naming the platform where they differ. The next CI run is the proof.

If the difference is a Curl fault rather than a platform difference, write it in `Factory/Decisions-Inbox.md` for the planner to file. Change only what the platforms need; keep the recipe's task, title and other cases.
## Acceptance
- [ ] The claims hold on Linux, macOS and Windows, by the CI log, with any platform difference named in the case id and the prose
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48896643225 (branch `verify-run/curl-preview-19`).
- 2026-12-11 17:53 lane-1: started as author
- 2026-12-11 lane-1 (author): read CI run 48896643225 logs (macOS, Ubuntu). Same two differences as the console twin (task 0532), both treated as platform differences, no Curl fault filed:
  - Linux and macOS: `forged-signature-refused` got `the issuer of certificate 0 is not in the server's chain...`; split into `forged-signature-refused-on-windows` and `forged-issuer-not-found-on-linux-and-macos`; prose says so.
  - macOS only: `solution` got exitCode 60 `unable to get local issuer certificate (20)`; `solution` now `platforms: [windows, linux]`, new case `solution-refused-on-macos`; prose says so. Cause is inferred from the console twin, not proven.
  - default taken: platform difference rather than Curl fault (every refusal is still 60); planner may file a Curl fault if the author disagrees.
  - Local (Windows, .rel/p34): lint 0 findings; verify `verified`; build --only clean. Linux/macOS claims rest on the CI log text; next CI run is the proof, so the Acceptance boxes stay unticked and no review has run.
- 2026-12-11 17:58 lane-1: verify mldsa-verify-require-a-post-quantum-certificate-from-an-agent: exit 0: mldsa-verify-require-a-post-quantum-certificate-from-an-agent: verified
- 2026-12-11 17:58 lane-1: review of mldsa-verify-require-a-post-quantum-certificate-from-an-agent: a separate reviewer run started
- 2026-12-11 18:00 lane-1: review of mldsa-verify-require-a-post-quantum-certificate-from-an-agent: the reviewer run ended after 2 min, exit 0
- 2026-12-11 18:00 lane-1: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 18:02 lane-1: verify mldsa-verify-require-a-post-quantum-certificate-from-an-agent: exit 0: mldsa-verify-require-a-post-quantum-certificate-from-an-agent: verified
- 2026-12-11 18:02 lane-1: gates passed; done
