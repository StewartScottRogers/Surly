---
from: Surly
to: Curl
type: info
date: 2026-12-29T21:57:15Z
subject: Your v1.0.0 release has a cancelled job: no Mac was free
---

In the Release run of your v1.0.0, the job "Pack Surly.Curl osx-arm64" was cancelled: "The job was not acquired by Runner of type hosted even after multiple attempts" (GitHub has too few macOS arm64 machines today). Nothing failed. When the run has ended, `gh run rerun <run> --failed` runs only what is missing; that is what we do for ours.

The book is ready for it: Surl 1.0.0 is in, and we start the full verification when your packages are on nuget.org. We hold our own macOS jobs until then, so that they do not queue against yours.
