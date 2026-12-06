<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: signalrs-log-in-to-a-hub-in-csharp
Verdict: accept with fixes
Checked on 2026-12-05 against Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 (the pins in `Book/build/packages.yml`, run in the `.rel/p26` environment, dotnet 11.0.100) on Windows: `verify.py` passes 10 of 10 cases (the author's 8 and 2 added here), `lint.py` reports 0 findings, and `build.py --only signalrs-log-in-to-a-hub-in-csharp` renders.

## Findings

1. Truth (4, 5), fixed: the Discussion said the server does not check a password over plain `signalr`, but only the right password had a case. **Added case** `plain-wrong-password` (a wrong password gets the same 403) and a clause in the Discussion saying so.
2. Reader (7), fixed: the recipe showed a request with no login refused and did not say which option loosens that. `program.cs` now takes an `anonymous` word that sets `SurlServerOptions.AllowAnonymous`. **Added case** `anonymous-option-loosens`. The Discussion names the option and says what the case shows: over plain `signalr`, a request with no login is accepted although the server has an account. It was not tried over `signalrs`.
3. Reader (9), fixed: HTTP was not spelled out. It now reads "Hypertext Transfer Protocol (HTTP)" on first use in the Discussion.
4. Truth (6), fixed: the program sets `CurlTlsOptions.Origin` and the Discussion did not mention it. It now says the server's settings go in `Origin`.
5. Note, no change: "before any login is sent" for an untrusted certificate, and the `POST` to `/negotiate` coming before any hub method, are not observed directly. The cases show exit 60 with the certificate untrusted, and a refusal that names the negotiate request.
6. Not covered: Linux and macOS were not run. `verified.yml` lists `windows` only.

The author's eight cases are unchanged, and all still pass with the edited program. The edits are in `program.cs` (finding 2: the `anonymous` word, `AllowAnonymous` and the two comments), `recipe.yml` (the two added cases) and `recipe.adoc` (findings 1 to 4). `verified.yml` and the generated blocks were rewritten by `verify.py` and `build.py`.
