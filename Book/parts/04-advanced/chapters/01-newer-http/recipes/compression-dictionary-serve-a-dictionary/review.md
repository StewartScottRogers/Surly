<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: compression-dictionary-serve-a-dictionary

Verdict: accept, with findings the reviewer fixed

An independent review: the reviewer did not write this recipe. Judged against `Book/REVIEW.md` with surl 0.4.0-preview.32 and curl 0.4.0-preview.31 on Windows. All 12 cases pass; lint is clean. Linux and macOS have not run.

1. Fixed: the Discussion said that the client sends the id back, with no case. The case `what-curl-sends` now shows it.
2. Fixed: "No client can cause an error here" went further than the cases. The sentence is narrower, and `unreadable-hash` covers a value that is no hash.
3. Fixed: nothing told a reader with a browser that dictionaries belong on `https`. `curl` uses dictionaries over plain `http`, to a host name that is not loopback as well, although RFC 9842 section 8 says MUST only over `https`. Seen twice, and reported to the lead as a possible fault in `curl`. The Discussion now says that dictionaries belong on `https`.
4. The same server over `https` was probed by hand and gave the same sizes; there is no case for it.
