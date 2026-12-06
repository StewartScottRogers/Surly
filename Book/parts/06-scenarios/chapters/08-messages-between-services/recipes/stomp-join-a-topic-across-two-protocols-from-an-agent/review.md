<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: stomp-join-a-topic-across-two-protocols-from-an-agent
Verdict: accept with fixes

Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, join.cs and verified.yml (status verified 2026-12-05, surl-mcp 0.1.16, curl-mcp 0.4.0.0, 6 of 6 cases pass on windows). I did not re-run verify; the prose edits below touch no case.

1. Fixed (rubric 4, 5): the Discussion said the broker has no idle timeout, and that one would end the MQTT 5 subscription. No case shows either. Removed the sentence.
2. Fixed (4): `text` was given as `order 1002`, but the program matches `order 1002\n` and the case's stdout carries the line feed. The Discussion now says so.
3. Fixed (4): "The store can trail the subscriber by a moment" was a guess with no case. Reworded to say why the agent asks again ("in case"), which is what the program does.
4. Fixed (6): `-s`, `-m` and `-o` were used but not explained. Added one sentence saying what each does here.
5. Fixed (5): "retained messages are MQTT's alone" was a universal; the case proves only that this STOMP subscriber was not sent it. Reworded.
6. Fitness (1, 3): the Solution answers the Problem (the destination-to-topic map and a crossing test). The ping loop is needed because the subscription is not in place at once, and is explained. No option exists only to pass the test.
7. Left for the author (note, no change): the Problem is one sentence with two asks. Acceptable for a machine index (11), but the title says "Topic" while the dotted and queue cases are refusals the Problem does not hint at.
