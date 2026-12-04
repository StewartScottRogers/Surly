<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: surl-browse-a-queue-from-an-agent
Verdict: accept with fixes
Checked against the Surl v0.1.16 pins (`.rel/p23`, d865bc0e1): surl-mcp 0.1.16, ModelContextProtocol.Core 2.4.0, dotnet 11.0.100 on windows, 2026-12-03; `verify.py` reports verified (6 of 6 cases pass) and `lint.py` 0 findings. Claims were also read against the `browse_queue` and `publish_message` sources and `surl --aihelp messages`.

## Findings

1. Fixed (rubric 2, 11): the title "Browsing a Queue" was nearly the same as "Browsing a Queue from an Agent" (`amqp-browse-a-queue-from-an-agent`), and did not say that this recipe seeds the queue or uses an agent. Changed in `recipe.yml` and the `recipe.adoc` heading to "Seeding a Queue and Browsing It from an Agent".
2. Fixed (rubric 2, 11): the Problem said "queue" and "put messages on a queue" twice over, and did not state what sets it apart, that no client program is needed. Rewritten as one sentence.
3. Fixed (rubric 9): UTF-8, used in the `binary` claim, was not spelled out. The Discussion's payload sentence now says "not UTF-8 (8-bit Unicode Transformation Format) text".
4. Fixed (rubric 5, 7): "The queue must be declared" claimed more than the `undeclared` case shows and gave no reason for the refusal. It now says the queue must exist, that `publish_message` does not create one, and that `--queue jobs` is what makes `jobs` exist here. No loosening option is involved.
5. Fixed (rubric 4): the Discussion did not say what the exit code means. Added one paragraph: the program exits 0 in every case, and a tool error is printed after `tool error:`.
6. Not changed: the definition of `in_flight_count` (delivered and not yet acknowledged) is shown here only at `0`. It matches the tool's result as the source describes it; a non-zero count needs a consumer, which is outside this Problem.
7. Not changed, outside this lane: the chapter's introduction (`chapter.adoc`) speaks only of retained messages on topics, though the chapter is "Retained Messages and Queues". One sentence about queues would cover this recipe.

No cases added or changed. `build.py` was not run after the prose and title edits; the runner's build should regenerate the index with the new title.
