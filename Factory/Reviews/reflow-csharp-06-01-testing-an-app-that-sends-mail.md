<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-06-01-testing-an-app-that-sends-mail

Verdict: accept with fixes

Scope: I read the 21 programs below against the human-readable-csharp skill, against the old versions (`git diff`), against each recipe.yml's expectations and against recipe.adoc. Each recipe has a `verified.yml` dated 2026-12-07, written after its `.cs` was last changed, with every case `pass` (Windows). The diff touches only the `.cs` files. No `#:package` line, `using` directive, `// Run:` header, MSTest attribute, Surl or Curl API name, MCP tool name or tool argument key changed. I checked every backticked identifier in each recipe.adoc against the new program, and none names a local that was renamed.

1. smtp-catch-every-address-in-one-mailbox-in-csharp, `catch-all.cs`. **Fixed.** This was the only program in the chapter that still called the case argument `mode`. Every other program renamed it to `scenario`, including its from-an-agent twin. I renamed it to `scenario` as well (4 uses; recipe.adoc and recipe.yml do not name it) and re-ran `verify.py`. All four cases pass. Apart from that the reflow is sound: `[.. ]` became `.ToArray()`, the send branch moved to `SendInvitations` with an early return, and the POP3 read moved to `ReadCatchAllListing`. The output and the exit code are unchanged.

2. smtp-fail-a-test-on-a-wrong-recipient-in-csharp, `stray-recipient.cs`. Accept, one nit left as is. `SendWelcomeMailAsTheApp` returns `true` when the send was *refused*, which its name does not say. The call site `bool wasRefused = SendWelcomeMailAsTheApp(recipients);` makes it clear, so I did not rename it. Everything else is behaviour-preserving: the `no-domain` server options, the recipient switch, the printed lines and `return wasRefused ? 1 : 0`.

3. smtp-collect-mail-as-it-arrives, `collect-mail.cs`. Accept, one nit left as is. `CollectDelivery` still casts with `(StoreChangedEvent)surlEvent`. A property pattern (`is not StoreChangedEvent { Change: StoreChange.Delivered } change`) would match the skill, but it would also silently skip an event of the wrong type where the cast throws. The query makes that impossible, but it would still be a change in behaviour, so I kept the cast. `ParseMessageName` slices the same ranges as before (`ownerEnd + 1` equals the old `owner.Length + 1`). The two-second wait and the `lock` around the printed list are unchanged.

4. smtp-wait-for-mail-on-a-fake-clock, `program.cs`. Accept. `FakeClock` and `FakeTimer` keep their behaviour. `IsOneShot` names the old condition, `Arm` gains a guard clause, and the new comment in `Advance` explains why timers fire outside the lock. That is the kind of comment the skill allows. `SendWelcomeMailAsTheApp` now reads `server.BoundUrl` inside `Task.Run`, which gives the same value as before.

5. The remaining 17 programs: accept, no findings.
   - imap-test-a-shared-team-folder-from-an-agent and -in-csharp, `team-folder.cs`
   - pop3-empty-mailboxes-after-a-run, `empty-mailboxes.cs`
   - smtp-assert-mail-in-an-mstest-fixture, `mail-fixture.cs`
   - smtp-catch-every-address-in-one-mailbox-from-an-agent, `catch-all.cs`
   - smtp-check-a-mail-attachment-from-an-agent and -in-csharp, `check-attachment.cs`
   - smtp-check-the-mail-an-app-sent-from-an-agent and -in-csharp, `check-signup.cs`
   - smtp-fail-a-test-on-a-wrong-recipient-from-an-agent, `stray-recipient.cs`
   - smtp-review-an-apps-mail-against-rules, `review-mail.cs`
   - smtp-route-mail-through-aliases-from-an-agent and -in-csharp, `route-mail.cs`
   - smtp-survive-a-temporary-rcpt-failure-from-an-agent and -in-csharp, `retry-send.cs`
   - smtp-test-a-password-reset-mail-from-an-agent and -in-csharp, `reset-link.cs`

   Across these, the reflow made the same four kinds of change:
   - The repeated MCP host start-up became `StartHost`.
   - Terse names became domain names (`which`/`mode` → `scenario`, `id` → `serverId`, `smtp` → `smtpUrl`, `got`/`want` → actual/expected).
   - Long one-liners became named locals and one-operation-per-line LINQ.
   - `if`/`else` blocks and ternary `Console.WriteLine` calls became guard clauses.

   In every program the order of the printed lines, their text and the exit codes match the old version and recipe.yml's `stdout`/`stdout-matches`. Three places needed a closer look, and each keeps its behaviour:
   - smtp-check-a-mail-attachment-in-csharp and smtp-check-the-mail-an-app-sent-in-csharp: the `SmtpClient` and `MailMessage` are still disposed before the IMAP read begins.
   - smtp-review-an-apps-mail-against-rules: `OutsideAddresses` is now an iterator, but `AddRange` consumes it at once, so the problems keep their old order.
   - smtp-assert-mail-in-an-mstest-fixture: the `SignupMailer` constructor parameters `stranger`/`swap` became `alsoMailsAStranger`/`mailsTheWrongPerson`. They are named arguments inside the program only, and the MSTest `mode` property key is unchanged.
