# Revise mldsa-verify-require-a-post-quantum-certificate: pass on Linux and macOS
key: revise-mldsa-verify-require-a-post-quantum-certificate-linux-macos
kind: revision
recipe: mldsa-verify-require-a-post-quantum-certificate
depends: []
status: done
## Why
In CI run 48896643225 (branch `verify-run/curl-preview-19`), the first runs of this batch-18 recipe on all three platforms, it breaks outside Windows. On Linux and macOS, case `forged-signature-refused` gets curl's message `the issuer of certificate 0 is not in the server's chain, so its ML-DSA signature cannot be verified` instead of the expected one, and on macOS case `solution` exits 60 where it expected 0: the chain the recipe serves may reach curl differently there. A Windows lane cannot run it there: read the failing jobs' logs (`gh run view 48896643225 --log-failed`, or `gh api repos/StewartScottRogers/Surly/actions/jobs/<job id>/logs`) for the whole output, and change the recipe so its claims hold on all three platforms, naming the platform where they differ. The next CI run is the proof.

If the difference is a Curl fault rather than a platform difference, write it in `Factory/Decisions-Inbox.md` for the planner to file. Change only what the platforms need; keep the recipe's task, title and other cases.
## Acceptance
- [ ] The claims hold on Linux, macOS and Windows, by the CI log, with any platform difference named in the case id and the prose
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48896643225 (branch `verify-run/curl-preview-19`).
- 2026-12-11 17:47 lane-2: started as author
- 2026-12-11 lane-2 (author): read CI run 48896643225 logs (macOS shard 2, Ubuntu shard 2). Two differences, both treated as platform differences, no program fault filed (Curl refuses in every case; only message and stage differ):
  - Linux and macOS: forged leaf is refused with `the issuer of certificate 0 is not in the server's chain...` (curl does not match the sent intermediate to the forged leaf there); Windows says `the ML-DSA-65 signature of certificate 0 does not verify`. Split case into `forged-signature-refused-on-windows` and `forged-issuer-not-found-on-linux-and-macos`; prose says so.
  - macOS only: `solution` exit 60, `unable to get local issuer certificate (20)` from curl's OpenSSL, before --mldsa-verify runs (RSA chain passes there). `solution` now `platforms: [windows, linux]`; new case `solution-refused-on-macos`; prose says so. Cause on macOS is my inference (OpenSSL there not accepting the ML-DSA-signed chain), not proven.
  - default taken: platform difference rather than Curl fault (the refusals are still exit 60); if the author thinks the Linux/macOS issuer matching or the macOS OpenSSL result is a Curl bug, the planner may file it.
  - Local (Windows, .rel/p34): lint 0 findings; verify `verified`; build --only clean. Linux/macOS claims rest on the CI log text only; the next CI run is the proof, so the Acceptance boxes stay unticked until then and the review lane has not run.
- 2026-12-11 17:50 lane-2: verify mldsa-verify-require-a-post-quantum-certificate: exit 0: mldsa-verify-require-a-post-quantum-certificate: verified
- 2026-12-11 17:50 lane-2: review of mldsa-verify-require-a-post-quantum-certificate: a separate reviewer run started
- 2026-12-11 17:52 lane-2: review of mldsa-verify-require-a-post-quantum-certificate: the reviewer run ended after 3 min, exit 0
- 2026-12-11 17:52 lane-2: the reviewer changed recipe.adoc; lint, verify and build again
- 2026-12-11 17:53 lane-2: verify mldsa-verify-require-a-post-quantum-certificate: exit 0: mldsa-verify-require-a-post-quantum-certificate: verified
- 2026-12-11 17:53 lane-2: gates passed; done
