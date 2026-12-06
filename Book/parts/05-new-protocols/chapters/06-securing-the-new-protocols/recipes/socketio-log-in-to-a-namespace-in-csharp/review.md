<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: socketio-log-in-to-a-namespace-in-csharp
Verdict: send back
Checked against Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 (the pins in `Book/build/packages.yml`), dotnet 11.0.100, on Windows, 2026-12-05: `verify.py` passes 9 of 9 cases, `lint.py` reports 0 findings, and a scratch copy of `program.cs` outside the repository probed the token account. Linux and macOS were not run.

## Findings

1. **A claim and the advice built on it are false (Truth 4 and 5, Fitness 3).** The claim of `token-as-password-refused` ends "so no CurlAuthenticationOptions logs in to a token account", and the Discussion ends "From `Curl.Api`, give the server a user and a password." `CurlAuthenticationOptions` has an `XOAuth2Bearer` property. In the scratch copy, `Authentication = new CurlAuthenticationOptions { XOAuth2Bearer = "tok123" }` against `new SurlAccount("", "tok123")` over `socketios` printed `joined: ["chat","hi"]; login accepted True`, exit 0. The token `wrongtok` was refused with exit 22 and `Not authorized`; the right token over plain `socketio`, with no loosening option, was refused the same way. The agent recipe `socketio-log-in-to-a-namespace-from-an-agent` already says `--oauth2-bearer tok123` is accepted.
   To satisfy:
   - Add a `bearer` word to `program.cs` that sets `XOAuth2Bearer` from the password argument.
   - Add a case such as `token-as-bearer-joins`: args `["socketios", "", "tok123", "token", "bearer"]`, exit 0, stdout as in `solution`. A wrong-token case and a plain-`socketio` case are worth adding if the Discussion says either.
   - Cut the "so no CurlAuthenticationOptions ..." clause from the claim of `token-as-password-refused`. The two refusal cases themselves are correct.
   - Rewrite the last Discussion paragraph: the user-name and password forms are refused, `XOAuth2Bearer` (as `--oauth2-bearer`) logs in.
   I did not add the case: it needs a program change, and the existing claim that contradicts it is one I may not edit.

2. **"Before any login is sent" is not asserted (Truth 5).** `untrusted-certificate` checks only exit 60 and `PeerFailedVerification`. The statement follows from the TLS handshake preceding the join (`rfc8446`), but the program does not ask the server whether it judged a login. Not blocking. A server-side check in that scenario would prove it; otherwise the author may leave it resting on the citation.

## Checked and sound

- The Solution does what the Problem asks: refused without a login, refused over plain `socketio`, accepted over `socketios` with no loosening option.
- The refusals for a wrong password, an unknown user, no login and the right password over plain `socketio` print the same line in the probe: `curl code 22 HttpReturnedError: Socket.IO server refused namespace /: {"message":"Not authorized"}`.
- The refusal over plain `socketio` is explained and the loosening option is named and shown.

## Minor fixes made (all in `recipe.adoc`; no case changed or added)

1. "takes the same choices as the `surl` command line" became "carries the choices made on the `surl` command line": nothing tests that the two sets are the same.
2. "the JSON array the console recipe shows" became "a JavaScript Object Notation (JSON) array whose first item is the event name": the acronym was not spelled out, and the sentence needed the other recipe.
3. "A refusal is a different exception" became "A refusal is an exception": no other exception had been mentioned.

## Outside this recipe

The console recipe `socketio-log-in-to-a-namespace` ends "From `curl`, give the server a user and a password" and covers only the `-u` forms. Given finding 1 and the agent recipe, it probably needs the same `--oauth2-bearer` case. I did not run it or change it.
