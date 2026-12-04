<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-collect-delivered-mail-with-a-callback
Verdict: accept with fixes
Checked against Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8 and dotnet 11.0.100 on windows, on 2026-12-03 (independent reviewer run): after the fixes, lint 0 findings, verify 6 of 6 cases pass, build succeeds. `OnEvent` and `ListMessagesAsync` were read in the package's XML documentation, `StoreChangedEvent` and the unknown-recipient rule (ADR-0050) in the pinned Surl source. Linux and macOS were not run.

## Findings
1. Fixed (rubric 4): the Discussion said each send's `CurlResponse` is `250`, and that mail to `cy@example.com` is accepted with `250`, but no case looked at a reply. `unknown-address` prints only `collected 0`, which does not show that the send was accepted. **Added the missing case `replies`**, with a `replies` mode in `collect-deliveries.cs` (and its line in the header comment): three sends to Ann and Bob and one to `cy@example.com`, each reply printed, then three deliveries collected. The five earlier cases are unchanged and still pass.
2. Fixed (rubric 5): `rfc5321` was cited for refusing to reject unknown recipients. RFC 5321 permits a `550` there; not sending one is `surl`'s choice. The sentence now says both, citing `rfc5321` for the permission and `surl-readme` for the choice.
3. Fixed (rubric 4): "until the returned registration is disposed" had no case. It now says what the program does: `using` disposes the registration when the program ends.
4. Fixed (rubric 9): Uniform Resource Locator (URL) is spelled out on first use.
5. Fixed (wording): "asked for the one UID after `UID - 1`" is now "asked for one message after UID minus 1".
6. Fixed (rubric 7): added a See Also pointer to `smtp-catch-mail-for-unknown-addresses`, for a reader who wants to keep the discarded mail.
7. Left as is: "it runs on the server's event stream, not the test's thread" has no case. It restates the `OnEvent` API documentation and explains the `ConcurrentQueue`.
8. Outside this recipe, not changed: `smtp-confirm-a-delivery-without-polling-from-an-agent` and `smtp-catch-a-refused-seed-from-an-agent` cite `rfc5321` in the same way as finding 2.
