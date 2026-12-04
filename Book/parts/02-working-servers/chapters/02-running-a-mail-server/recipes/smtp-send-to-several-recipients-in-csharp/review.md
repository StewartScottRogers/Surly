<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-send-to-several-recipients-in-csharp
Verdict: accept with fixes
Checked against Book/REVIEW.md, with Surly.Surl.Api 0.1.16 and Surly.Curl.Api 0.4.0-preview.8 on dotnet 11.0.100, windows, 2026-12-03: after the fixes below, lint.py reports 0 findings and verify.py passes 9 of 9 cases. The README and mail-store source of Surl d865bc0e1 were read for the claims noted.

## Findings
1. Fixed, and a case added: the Discussion said the server offers only CRAM-MD5 without Transport Layer Security and that Curl.Api uses it, with no case. Added `login-without-password` at the end of recipe.yml, and a `login` mode to send-notice.cs (one line in its header comment, one `case` in its switch) that prints the server log's `Login accepted` line. The Discussion now says the log records the login. The eight earlier cases are unchanged. That the server offers no other login was seen in the verbose log (`250 AUTH CRAM-MD5`) during this review; the new case asserts only the login that was used.
2. Fixed: the Discussion said `ReadMessageAsync` returns the exact bytes and that neither it nor `ListMessagesAsync` sets a flag. No case checks either. Replaced with what the `header` case does with `Bytes`.
3. Fixed: Carol's refusal had no reason given. Added that `surl` does not relay mail to a domain it does not serve, citing surl-readme. The citation was also added to the sentence on why an unknown mailbox is answered 250, which now says the reply does not reveal which addresses exist.
4. Fixed: "deliveries happen in order" now says the server delivers in the order the recipients were named. The program's wait depends on this. No case isolates it; it was checked in `MailboxStore.DeliverPending`, and the callback runs one event at a time (`SurlServer.OnEvent` documentation).
5. Fixed: URL and CRAM-MD5 are now spelled out on first use.
6. Fixed: `protocols` listed `imap`, but the program serves and speaks only SMTP; it is now `[smtp]`. Added `SurlEventKind` and `StoreKind` to `api-types` and named both in the Discussion.
7. Noted, not changed: `unknown-in-domain` reads the delivery list as soon as Gus's event arrives, and `nobody@example.com` is named after Gus, so the list alone would not catch a later event. The claim holds because an address with no mailbox has no owner to deliver to: the verbose log shows `Mail for nobody@example.com discarded: no such account` and `Message stored: 248 bytes for 1 recipients`. Naming the unknown address first would make a future version of the case stronger.
