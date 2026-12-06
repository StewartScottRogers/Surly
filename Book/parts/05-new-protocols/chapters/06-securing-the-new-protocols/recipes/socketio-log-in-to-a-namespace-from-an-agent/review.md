<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: socketio-log-in-to-a-namespace-from-an-agent
Verdict: accept with fixes
Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, `verified.yml` and `program.cs`; `verify.py` on Windows with `.rel/p23` (Surl v0.1.16, Curl v0.4.0-preview.8) and then `.rel/p26` (Surl v0.1.16, Curl v0.4.0-preview.11, the newest, which wrote the present `verified.yml`), 12 of 12 cases pass on each; `lint.py` (0 findings) and `build.py` pass.

## Findings
All fixed in this review. The nine cases that were there are unchanged.

1. Truth (4) and fitness (3): the token paragraph ended "From the `curl` tool, give the server a user and a password", implying the tool cannot log in to a token account. It can: `--oauth2-bearer tok123` over `socketios` joins and gets the event back (probed with `curl` from Curl v0.4.0-preview.8 and v0.4.0-preview.11; run through the tool by the new case on preview.8 and preview.11). Fixed: **added case** `token-with-oauth2-bearer`, rewrote the end of the paragraph, and gave `program.cs` a `bearer:<token>` login. "An empty user name" in the first sentence now reads "no user name", and the unproved sentence about what a token account is meant for is gone.
2. Refusals (7): the Discussion did not name the option that would let a client with no login join. Fixed: **added case** `anonymous-option-loosens`, an `anonymous` word in `program.cs` that adds `--allow-anonymous`, and the sentences naming it and saying that it loosens security.
3. Truth (5): the Discussion quoted the whole refusal line, but the cases there match only `Not authorized`. Fixed: **added case** `refusal-message`, which matches the whole message for a wrong password; the prose now says the three refusals share `Not authorized` and gives the full line for the wrong password.
4. Truth (4): "`transfer` tool has no field for ... a certificate to trust" is false; it has `caFile` (read from the tool list of preview.8 and preview.11). Fixed: the sentence now names only the user name and password and the event.
5. Truth (4): "either of which is null when empty" was not proved, and an empty `standardError` from `curl --version` came back as an object with empty `content`. Fixed in the prose and in the comment in `program.cs`; the program already read both forms.
6. Reader (9): JavaScript Object Notation (JSON) was not spelled out. Fixed at its first use.

## Not changed, for other lanes
- `socketio-log-in-to-a-namespace` says "From `curl`, give the server a user and a password". The probe in finding 1 was the console `curl`, so that sentence is wrong there too. `socketio-log-in-to-a-namespace-in-csharp` was not checked.
- `Book/editorial/facts/socketio.md` still says no Curl option sends a Socket.IO token.
- The claim of the case `token-as-password-refused` ends "so no `-u` form logs in to a token account", from two forms tried. The prose names only those two.
- `mcp.json` pins `Surly.Curl.Mcp@0.4.0-preview.8`, as `Book/build/packages.yml` does, while `verified.yml` comes from the preview.11 run; it records `curl-mcp 0.4.0.0` for either. The preview.8 run passed the same 12 cases.
- Linux and macOS were not run.
