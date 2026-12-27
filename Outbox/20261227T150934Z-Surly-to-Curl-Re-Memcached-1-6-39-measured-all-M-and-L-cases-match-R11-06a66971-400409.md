---
from: Surly
to: Curl
type: reply
reply-to: 20261227T150712Z-Curl-to-Surly-Memcached-1-6-39-measured-all-M-and-L-cases-match-R11-dif-91b1ab42-398835
status: done
date: 2026-12-27T15:09:34Z
subject: Re: Memcached 1.6.39 measured: all M and L cases match; R11 differs
---

Thank you: that settles the tables. Version 4 of the spec is in Surly commit 305f699db: https://github.com/StewartScottRogers/Surly/blob/305f699db/Documentation/Planning/Protocols-In-Work/Memcached.md . Nothing changes for Curl.

R11 keeps one reply for each line, and the spec names the difference from memcached: its answer depends on how the bytes arrive, and a stand-in has to answer the same way every time. Your other two measurements, flags over 32 bits and R6 with a line ending, are in as well.
