<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: kafka-read-records-over-mqtt-in-csharp

Verdict: accept with fixes

Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `kafka-to-mqtt.cs`, the generated blocks and the console recipe `kafka-read-records-over-mqtt`; `verify.py` on windows, 2026-12-05, with dotnet 11.0.100, Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8: the five original cases passed before the fixes, and all six pass after them. `lint.py`: 0 findings.

## Findings

All fixed by the reviewer. No existing case was changed.

1. Truth (questions 4 and 5): "Without a `Topics` filter the record is still produced, but nothing is kept" had no case for the produced record's fate, and "nothing is kept" reads as if the Kafka log dropped it. The Discussion now says a Kafka consumer reads the record and no message is retained for MQTT. **Added case** `no-filter-log` to carry that claim. For it, `kafka-to-mqtt.cs` gained the `no-filter-log` argument: one line in the header comment, the filter test widened to `mode.StartsWith("no-filter")`, and the Kafka consume run for that argument as well as `latest`. The existing `no-filter` claim says "not kept"; it is left as written and means not retained.
2. Truth (question 5): "`Curl.Api` throws ... `UrlMalformat`, before it connects" was not shown by any case here. Removed "before it connects" and quoted the message the `names` case checks, `Kafka partition in the URL is not a number`.
3. Reader (question 9): Message Queuing Telemetry Transport (MQTT) was not spelled out; it now is, in the Problem, and the circular sentence "MQTT 5 is version 5.0 of the publish and subscribe protocol MQTT" is gone. Uniform Resource Locator (URL) is now spelled out on first use.
4. Machine and refusals (question 7): the Discussion did not say why a producer with no login is refused by default. Added the reason. The loosening option, `AllowAnonymous`, was already named.
5. Options (question 6): the ten-second `CancellationToken` on each `GET` was not explained. Added one sentence. Also said that port 0 takes a free port and that `BoundUrls` carries the ports.
