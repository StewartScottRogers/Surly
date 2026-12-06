<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: stomp-join-a-topic-across-two-protocols-in-csharp
Verdict: accept with fixes

Checked against Book/REVIEW.md, recipe.yml, recipe.adoc, join.cs and verified.yml (verified 2026-12-05 on windows: Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.11, dotnet 11.0.100; 6 of 6 cases pass). I did not re-run verify.py. This replaces the earlier self-review, which was against 2026-11-22 builds.

1. Fixed (minor, prose only): the Discussion claimed "The broker has no idle timeout: one would end the new service's MQTT 5 subscription...". No case tests it (rubric 4, 5). Sentence removed.
2. Fixed (minor, prose only): "Nothing tells the old service" was a guess; join.cs ignores the STOMP send's response body. Reworded to say the test does not read what the old service is told.
3. Not fixed, for the author (nit, rubric 7): the Discussion says the dotted name and the queue destination miss, but not why (a STOMP queue is point-to-point and is not a topic on the bus; the dot is not a level separator). A case would be needed for any such claim, so it is left out rather than guessed.
4. Not fixed (nit, rubric 9): GET and POST are used for the Curl.Api request methods without spelling out; they are the `HttpMethod` names, not protocol acronyms, so left.
5. Fitness and machine checks pass: the Problem is the reader's, the Solution matches the solution case, every remaining Discussion claim maps to a case (whole-file, broker-kept-the-last, stomp-not-sent-retained, dotted-name, queue-not-topic), and case ids are specific enough for a port. No cases changed or added.
