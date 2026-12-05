<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-send-mail-from-a-libcurl-port
Verdict: send back

Checked against the pinned packages in `.rel/p23` on windows, 2026-12-05: surl 0.1.16, curl 0.4.0-preview.8 (reports 8.22.0), Surly.Libcurl 0.4.0-preview.8, dotnet 11.0.100; `Book/REVIEW.md`, `verified.yml` (6 of 6 pass), a verbose `curl` run of the same exchange, and a scratch copy of `sendmail.cs` that counts its callback calls.

## Findings

1. The byte count is wrong (rubric 4 and 5). The `solution` case claims "its read callback hands libcurl the 126-byte message", and the Discussion says "Five lines make five calls to the callback and 126 bytes". The five lines total 123 bytes: the scratch copy summed 123, a file of the same lines is 123 bytes, and `curl` sends `MAIL FROM:<app@example.com> SIZE=123` for it. The 126 that `CURLINFO_SIZE_UPLOAD_T` reports also counts the 3-byte `.` CR LF line that libcurl adds to end `DATA`. The test passes because it checks only the printed number. To satisfy: reword the `solution` claim and the Discussion to say the callback hands over a 123-byte message and libcurl reports 126 bytes uploaded, the end-of-message line included. The expected output stays as it is. The reviewer may not change an existing case, hence the send-back.
2. The call count is wrong. The callback is called six times, not five: five calls return a line and the sixth returns 0 to end the message (measured: `calls 6`). The program's `reads` counts only the five that return data. To satisfy: say "five reads that return a line, and a sixth call that returns 0" in the `solution` claim ("in 5 calls") and in the Discussion.
3. Two refusal claims have no case (rubric 4): "Without a login, `surl` takes no mail", and "over a connection without TLS it offers only the CRAM-MD5 login ... libcurl ... uses it with no option to set". Both held when probed: `EHLO` answered `AUTH CRAM-MD5` alone, `MAIL FROM` without a login got `530 5.7.0 Authentication required` (`curl` exit 55), and `--login-options AUTH=PLAIN` ended in exit 67. To satisfy: add a case for each, or cut the sentences. The Discussion also does not name an option that loosens either default (rubric 7); name the one the Surl README gives, with a case, or say there is none.
4. "Delivery can take a moment after the program has exited" has no case, and the server's `250 Message accepted` arrives before the program exits (rubric 4). To satisfy: show or cite that delivery is deferred, or say only that the retry options bound the wait if message 1 is not there yet.

## Minor fixes made by the reviewer

- Spelled out Uniform Resource Locator (URL), Challenge-Response Authentication Mechanism with Message Digest 5 (CRAM-MD5) and Extended Simple Mail Transfer Protocol with authentication (ESMTPA) at their first use in the Discussion (rubric 9).

No case was added or changed. The C listing is not compiled by verify and was checked by reading only.
