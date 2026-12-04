<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-see-exactly-what-an-app-sent-in-csharp
Verdict: accept with fixes
Checked on 2026-12-04 against REVIEW.md, recipe.yml, recipe.adoc, see-dialogue.cs, verified.yml and the Surl.Api 0.1.16 documentation, with the .rel/p23 pins (Surl v0.1.16, Curl v0.4.0-preview.8): after the fixes below, lint.py reports 0 findings, verify.py passes 7 of 7 cases on windows (Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, dotnet 11.0.100), and build.py renders the page. Linux and macOS were not run.

## Findings
1. Fixed: `Dialogue` in see-dialogue.cs split each `SurlExchangeChunk` into lines by itself. Surl.Api documents a chunk as the bytes of one read or one write, so a line crossing two chunks would have printed as two, and a `MAIL FROM` or `RCPT TO` line could have been missed. It now joins each side's consecutive chunks before splitting. The expected output of every case is unchanged. No case forces a line to cross two chunks.
2. Fixed: the Discussion now says a chunk is one read or one write, not necessarily one line, and that the program joins them. This restates the API documentation (<<surl-readme>> is the recipe's source for the API), not a case.
3. Fixed: "keeps every exchange, byte for byte" overstated `RecordExchanges`. Surl.Api limits the number of exchanges kept and the bytes kept per exchange (`MaxRecordedExchanges`, `MaxRecordedBytesPerExchange`, `IsTruncated`). It now says "records each exchange, byte for byte up to the server's size limits".
4. Fixed: Uniform Resource Locator (URL) and Challenge-Response Authentication Mechanism with Message Digest 5 (CRAM-MD5) were not spelled out on first use in the Discussion.
5. Fixed: the Discussion did not say what `HttpMethod.Put` does here. It now says it is an upload, which on an `smtp://` URL sends the body as mail. The solution case shows this.
6. Fixed: added `rfc2195` to `references` in recipe.yml, cited it where CRAM-MD5 is introduced and listed it in See Also. It is the source for the answer holding a user name and a digest; the before-the-envelope case checks only that the line is base64.
7. Fixed: "the envelope decides where a message goes" cited only <<rfc5322>>, the message format. Added <<rfc5321>>, which defines the envelope. The landed-in-test case shows the behaviour.
8. No case added and no case changed. The Solution answers the Problem: the test fails within a bound and prints the recorded dialogue, which shows the wrong `RCPT TO`; the fixed case shows the passing run.
