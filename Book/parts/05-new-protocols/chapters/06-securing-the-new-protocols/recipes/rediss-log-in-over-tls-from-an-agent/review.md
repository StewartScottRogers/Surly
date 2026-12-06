<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: rediss-log-in-over-tls-from-an-agent
Verdict: accept with fixes
Checked against `recipe.yml`, `recipe.adoc`, `program.cs` and `verified.yml`, the two sibling recipes (console and C#), and `verify.py` on Windows with `.rel/p26` (Surl v0.1.16, Curl v0.4.0-preview.11) and `.rel/p23` (Curl v0.4.0-preview.8, the version `packages.yml` pins): 8 of 8 cases pass on both, p26 run last; `lint.py` and `build.py --only` clean. A scratch copy of the program with `-v`, run against p26, showed the `HELLO` replies, the identical `WRONGPASS` line for a wrong password and an unknown user, and the tool schemas.

## Findings

1. Truth (4, 5), fixed: the Discussion said `curl-mcp`'s `transfer` tool has no field for a login or a certificate to trust. It has `caFile`. The sentence now says it has `caFile` but no field for a login.
2. Truth and refusals (7), fixed, case added: the Discussion gave `NOAUTH` without saying why it is the default or what loosens it. I added the case `anonymous-option-loosens` (`--allow-anonymous`, no login, reads the key), an `anonymous` word to `program.cs` (argument, header comments, one server argument), and the matching Discussion sentences. The seven earlier cases are unchanged.
3. Reader (9), fixed: spelled out Uniform Resource Locator (URL) and JavaScript Object Notation (JSON) on first use in the Discussion.
4. Fitness and machine (2, 11), fixed: the first sentence of the Problem now names Redis ("Your Redis cache client").
5. For the author, not changed: the title "Redis Logins over TLS from an Agent" is not a verb phrase and leaves TLS unexpanded, against the default in `Factory/Policy/Defaults.md`. The C# sibling's title has the same form, so change them together if at all.
6. Outside this recipe, not changed: `mqtts-log-in-over-tls-from-an-agent` has the same wrong `transfer` sentence as finding 1. It needs a revision task.
7. Not covered: Linux and macOS were not run. `verified.yml` records `curl-mcp: 0.4.0.0` for both preview builds, so it does not show which preview it ran against.
