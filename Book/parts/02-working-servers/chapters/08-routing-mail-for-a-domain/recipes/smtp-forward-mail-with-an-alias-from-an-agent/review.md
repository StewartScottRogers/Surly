<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: smtp-forward-mail-with-an-alias-from-an-agent
Verdict: accept with fixes
Checked against `Book/REVIEW.md`, with `verify.py` run on the `.rel/p23` pins (surl-mcp 0.1.16, curl-mcp 0.4.0-preview.8) on windows, 2026-12-03: 10 of 10 cases pass after the fixes below; `lint.py` 0 findings; `build.py --only` renders the page.
## Findings
All fixed by this review. None is left for the author.

1. Option not needed (rubric 3): the program passed `--crlf` for `help.eml`, whose lines already end in a carriage return and line feed, while the Discussion and `recipe.yml` said none was needed. Removed from `forward-mail.cs` and from `curl-options`; the Discussion sentence reworded.
2. Claim with no case (rubric 4): "a timeout is the answer `{"timed_out":true}`, not a tool error". Added the missing case `wait-times-out`, with a `quiet` mode in `forward-mail.cs` that waits one second for a third delivery. The nine earlier cases are unchanged.
3. Claims with no case, removed (rubric 4): that `read_message` sets no `\Seen` flag, that `seed_mail` answers once the message is stored, and that delivery is asynchronous. The last now says only that the program does not assume the mail has arrived when `curl` exits.
4. Wider than the test (rubric 5): "Several routes to one mailbox make one copy" now names the one pair tested, the alias and the mailbox's own address. "Deliveries happen in order" now speaks of the marker's event following those of the message before it.
5. Problem and Solution disagreed (rubric 1): the Problem asked for confirmation with `list_messages`, but the Solution case confirms with `wait_for_event` and `read_message`. The tool name is gone from the Problem; the Discussion says `list_messages` is how the program counts messages.
6. Acronyms (rubric 9): spelled out URL, SMTP, IMAP and JSON on first use in the Discussion. The `rfc9051` citation moved to the IMAP login sentence.
