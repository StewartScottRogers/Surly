<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: mqtt5s-publish-and-subscribe-over-tls

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), by reading recipe.yml, recipe.adoc, verified.yml (nine cases pass on Windows, surl 0.1.18, curl 8.23.0, 2026-12-09), the generated claims block and the bibliography. I did not re-run verify.py; the fix below changes only a claim's text.

1. Fixed (minor, machine, item 12): the `wildcard` claim in recipe.yml was an unquoted YAML scalar containing ` #`, which YAML reads as a comment. The generated table showed the claim cut off at "the multi-level wildcard". I quoted the claim. I changed no case, command or expectation. The table shows the whole claim after the next build.
2. Open (truth, item 4): "The packets are the ones `mqtt5://` carries; only the wrapping differs" has no case behind it. The solution and `wildcard` cases show the same results over TLS, which supports "works the same", not "the same packets". Either say "the same publish and subscribe work as over `mqtt5://`" or add a case. Left for the author, since it is wording and I should not guess.
3. Open (truth, item 4): "port 8883, the port MQTT over TLS is registered on" is a claim from outside the recipe with no citation. Cite the registry in the bibliography, or drop "registered on" and say "the usual port".
4. Open (truth, items 4 and 7): `--allow-anonymous` is explained, but no case shows what a client sees without it. The Discussion does not say the refusal happens, so nothing is guessed. Item 7 asks that a refusal be explained when the recipe relies on one; the recipe simply avoids it. I did not add a case, because I did not run one. A case such as `no-anonymous`, with a server started without `--allow-anonymous`, would close this. Optional.
5. Open (minor, item 5): "A real broker keeps a subscription open" is a general claim. The `broker-stays-open` case proves only this surl without the option. Say "Without that option, `surl` keeps a subscription open", as the next sentence does.

Checked and fine:
- Fitness (items 1 to 3): the Solution does what the Problem asks, and it uses the simplest option set. `-k`, `-m` and `-S` are used only by claim cases and are explained as such.
- Reader (items 8 to 10): acronyms MQTT, TLS and "Transport Layer Security" are spelled out in the Problem. Cross-references (`mqtt5-publish-and-subscribe`, `stomps-log-in-over-tls`) exist, and each is a pointer, not a prerequisite. Voice is plain. No exclamation marks, "simply" or "just".
- Every option used (`--cert`, `--key`, `--allow-anonymous`, `--topic`, `--mqtt5-disconnect-after-retained`, `--cacert`, `-k`, `-d`, `--next`, `-s`, `-S`, `-m`) is explained with what it does here. The exit codes 0, 3, 28, 56 and 60 each have a case.
- Machine (items 11 and 12): case ids are specific and the claims state command, exit code and output.
