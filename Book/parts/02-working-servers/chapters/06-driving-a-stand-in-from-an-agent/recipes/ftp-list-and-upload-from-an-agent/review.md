<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: ftp-list-and-upload-from-an-agent
Verdict: accept with fixes
Checked against `Book/REVIEW.md`, `recipe.yml`, `recipe.adoc`, the program, `verified.yml`, and the pins in `.rel/p23` (surl-mcp 0.1.16, curl-mcp 0.4.0-preview.8, ModelContextProtocol.Core 2.4.0): `lint.py` 0 findings; `verify.py` 6 cases pass before the fixes and 9 after, on windows; tool descriptions and verbose FTP traces read with a throwaway copy of the program.

## Findings

All are fixed. The six cases that were there are unchanged.

1. Wrong claim: the Discussion said the `USER anonymous` command is refused. The trace shows `USER anonymous` answered `331 Password required`, and the refusal comes after `PASS`: `530 Login needs TLS first: send AUTH TLS`. Fixed in the prose, with Transport Layer Security (TLS) spelled out.
2. Wrong claim: `server_id` was said to be taken by every other `surl-mcp` tool. `list_servers` does not take it. The sentence now names `list_files` and `read_file`.
3. Claims with no case: the `550 No such directory` reply, and that `list_files` and `read_file` need no login and no listing option. Added three cases, as the rubric allows for missing ones: `listings-off-reply`, `anonymous-reply` (finding 1) and `store-alone`. The program gained the matching three arguments, a `Replies` function and a `ReadFile` function (the solution's `read_file` call moved into the latter; its output is the same), and its header comment lists the new arguments.
4. Rubric 7: the refusals did not say why they are the default or name the loosening option for each. Added both, and what exit codes `19`, `25` and `67` mean, citing `curl-manual` (added to `references` and See Also). Added that the upload still works without `--list-directories`, which case `listings-off` shows.
5. <<rfc959>> was cited for the hidden file being left out, which the Request for Comments does not say. The citation now sits on the name list. Removed "in the order `surl` lists them", which told the reader nothing. Added that `list_files` leaves the hidden file out too (cases `solution` and `store-alone`).
6. Rubric 9: URL was not spelled out. Fixed.
7. Rubric 2: the title did not say this is the agent's version and was nearly the same as the C# and console siblings. Now "Listing and Uploading over FTP from an Agent", in `recipe.yml` and `recipe.adoc`.

## Not changed

- The long listing is checked by type letter and name only, since size and date vary.
- `verified.yml` records windows only.
