<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-poll-until-the-mail-arrives

Verdict: accept

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `verified.yml`, the bibliography entry `rfc3501`, and the cross-referenced recipe keys; `lint.py` reports 0 findings and `verify.py imap-poll-until-the-mail-arrives` ran on the newest `.rel` pins (Windows) with 6 of 6 cases passing. Not run on Linux or macOS.

## Findings

1. No fixes needed. The earlier review's findings are met: the script reports a message number (not a UID), the Discussion says plain `SEARCH` answers sequence numbers and cites RFC 3501 (key `rfc3501`, present in the bibliography), and the missing per-search `-m` limit is stated openly with its consequence and its reason (keeping the example short).
2. Every Discussion claim maps to a case or restates one: the early empty search (`one-search-is-too-early`), the later find (`arrives-later`), the deadline and exit 1 (`deadline`), the immediate `67 Login denied` with `-S` showing the error (`login-fails-at-once`), and `--retry` not waiting (`retry-does-not-wait`). The nine-pause arithmetic follows from the script. The claims about substring subject matching and sequence-number renumbering are cited to RFC 3501 rather than tested; they are stated as the protocol's behaviour, which the citation covers.
3. Options used all appear in the Discussion with what they do here, acronyms (SMTP, IMAP, URL, POSIX) are spelled out on first use, and the voice is plain with no exclamation marks, "simply" or "just". The See Also keys resolve to existing recipes.
4. Nit, not blocking: "the search matches any message with that subject, old or new" has no case of its own. It is a plain consequence of `SEARCH` and the sentence offers the remedy, so it is left as is.
