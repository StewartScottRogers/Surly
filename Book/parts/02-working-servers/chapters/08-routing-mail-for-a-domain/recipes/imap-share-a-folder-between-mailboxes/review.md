<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: imap-share-a-folder-between-mailboxes
Verdict: accept with fixes
Checked against the pins in `.rel/p23` on 2026-12-03: surl 0.1.16 (Surl v0.1.16, d865bc0e1) and Curl v0.4.0-preview.8 (e3ec942795, reports curl 8.22.0): 12 of 12 cases pass on windows, including the one added here; lint reports 0 findings. Not run on linux or macOS.
## Findings
1. Added a case, `ann-namespace`. The Discussion spoke of `NAMESPACE` with no case. Ann's `NAMESPACE` names `Shared/` with the separator `/`, and the Discussion now says so. The eleven existing cases are unchanged.
2. Fixed: the Problem did not name the protocol, which a search or the index needs. Internet Message Access Protocol (IMAP) is now spelled out there, its first use.
3. Fixed: Uniform Resource Locator (URL) and unique identifier (UID) were not spelled out.
4. Fixed: "the folder is stored once, not copied into each mailbox" claimed storage that no case tests. It now says both members open the same folder.
5. Fixed: the line-ending sentence said mail needs carriage return and line feed because an append states the size. The two facts are now separate: mail expects those line ends, and `curl` does not convert them in an append.
6. Fixed: the Problem asks to check that a third mailbox cannot see the folder, and the Solution block only appends and reads. The Discussion now gives the command for Carol's check (the `carol-lists` case, on port 8080 as the Solution shows it). "Carol sees `Shared/ops` only" now reads "`Shared/ops` and not `Shared/team`", since Carol's list also has `INBOX` and `Shared`.
7. Fixed: "no option changes it" was a claim about every option with no case. The sentence now says how to let Carol in: add her to the members.
