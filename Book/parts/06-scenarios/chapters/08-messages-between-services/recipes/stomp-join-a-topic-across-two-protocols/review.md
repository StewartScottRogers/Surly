<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: stomp-join-a-topic-across-two-protocols
Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12) and Book/AI.md, after `lint.py` (0 findings) and `verify.py` on the pinned programs (surl 0.1.16, curl 8.23.0, windows): 6 of 6 cases pass.

## Findings

1. Fixed (item 9): "POSIX" was not spelled out. The Solution now says "a shell that follows the Portable Operating System Interface (POSIX) standard".
2. Fixed (items 4, 5): the Discussion said "`surl` warns on start". No case checks it. Removed the clause.
3. Fixed (items 4, 5): the Discussion said `-d` would drop the line feed that `--data-binary` keeps. No case runs `-d`. Reworded to what the test shows: `--data-binary` sends the bytes as read, and the file has one message a line (case `whole-file`).
4. Fixed (items 4, 5): the Discussion said "the broker has no idle timeout here" and what one would do. No case supports it. Removed the sentence.
5. Left, for the author (item 3): `--topic "orders/#;retain"` is not needed for the Solution; it serves only the `broker-kept-the-last` and `stomp-not-sent-retained` cases. The Discussion says what it does, so it stays, but a reader who wants only the crossing can drop it. Consider a sentence saying so.
6. Left (item 4): "An MQTT 3.1.1 subscriber would not do here" because it ends after the retained message is sent. `broker-kept-the-last` shows that read exits 0 with the retained message, not that it ends the subscription for lack of a retained one. Acceptable as stated; a case with no retained message would prove it.
7. Checked, no change: Problem is in the reader's words and the title and first sentence would be found by a search for STOMP to MQTT. Both refusals (dotted name, queue) are cased, and the Discussion says nothing crosses and that only the new service's silence shows it. No exclamation marks, "simply" or "just". Case ids and claims are specific enough for a port to implement from. No case was changed or added.
