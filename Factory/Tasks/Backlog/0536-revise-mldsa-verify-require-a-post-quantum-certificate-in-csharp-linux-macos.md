# Revise mldsa-verify-require-a-post-quantum-certificate-in-csharp: pass on every platform, every run
key: revise-mldsa-verify-require-a-post-quantum-certificate-in-csharp-linux-macos
kind: revision
recipe: mldsa-verify-require-a-post-quantum-certificate-in-csharp
depends: []
status: ready
## Why
In CI run 48915186341 (branch `verify-run/curl-preview-19`), the last check before the Curl v0.4.0-preview.19 re-pin reaches master, this recipe breaks. On Linux and macOS, case `forged-signature-refused` gets `the issuer of certificate 0 is not in the server's chain, so its ML-DSA signature cannot be verified`, and on macOS case `solution` is refused with `unable to get local issuer certificate (20)`. The console twin had the same and was revised by task 0532 (which passes now): do what it did. Read the failing jobs' logs (`gh run view 48915186341 --log-failed`) for the whole output; a Windows lane cannot run Linux or macOS, so the next CI run is the proof.

If the difference is a Curl fault rather than the platform or the recipe, write it in `Factory/Decisions-Inbox.md` for the planner to file. Change only what is needed; keep the recipe's task, title and other cases.
## Acceptance
- [ ] The claims hold on Linux, macOS and Windows in every run, by the CI logs, with any platform difference named in the case id and the prose
- [ ] `recipe.yml` claims match the program; lint, verify (source `.rel/p34/env.sh`) and build pass; a fresh review accepts
## Log
- 2026-12-11 planner (interactive): filed from CI run 48915186341 (branch `verify-run/curl-preview-19`).
