<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Writer guide

For an agent writing a batch of recipes. One page on purpose: the method is `../AI.md`, the
rubric `../REVIEW.md`, the decisions in `../../Documentation/Planning/Decisions/`. Read those
three when this page sends you there, not before.

## Your batch
The lead names 8 to 10 recipe keys from `plan.yml`. Each row gives the title, part, chapter,
surface (console, csharp, mcp), protocols and the reader's task. Write only those. Others write
other keys at the same time: touch only your recipes' folders and the fact sheets you add to.

## Read, in this order, and nothing else unless you need it
1. `facts/<protocol>.md` for each protocol in your batch: what surl and curl do, their options,
   refusals, exit codes and MCP tool arguments, already probed. If a sheet is missing or wrong,
   probe, then fix or add to it (format: `facts/README.md`) so the next writer does not probe again.
2. One finished recipe of your surface that the lead names, as the model of length and voice.
3. `../AI.md` "Rules that do not bend", and `../REVIEW.md`.
Do not read the Surl or Curl READMEs or `--aihelp` end to end; look up one thing, then record it.

## Tools (run from `Book/`, after the environment line the lead gives you)
- `python3 build/plan.py scaffold <key> ...` makes each folder from its template.
- `python3 build/probe.py "<surl args with {port}>" "<curl command with {port}>"` tries a claim.
- `python3 build/tools.py surl-mcp|curl-mcp [tool]` prints MCP tools and their argument names.
- `python3 build/verify.py -q --no-write <key> ...` runs your cases; prints only what broke.
- `python3 build/lint.py <key> ...` checks shape for your recipes only.
- Your recipe's book text: `cd build && python3 -c "import build,recipes; [build.write_recipe_files(r,s) for _,_,r,s in recipes.recipes({'<key>'})]"`, then read its `.generated/solution.adoc`.

## Rules that catch most mistakes
- Every claim in the Discussion is a case that passes; at least two cases; a claim no case can
  show is left out or cited. Probe before you claim.
- A loosening option (`--allow-anonymous`, `--self-signed`, `--allow-plaintext-auth`, `--auth`, ...)
  gets a case without it (the refusal) and with it, on two servers and ports if needed.
- A measured time is claimed only in ways a slow machine cannot break: a floor ("2 s or more",
  no ceiling), a limit far below the failure it rules out (cancelled in under 20 s when a stuck
  transfer hangs 60 s), or a comparison inside one program (together took less than one after
  another). Never a window like "2 to 4 s".
- Every file a command uses is a `fixtures:` entry; the build shows the reader each one being made
  (`mkdir`, `printf`, a heredoc), so prose never assumes a file is already there.
- Certificates and keys come from `setup:` (openssl, ssh-keygen), never fixtures. Seed stores
  with `seed:`; test a restart with `restart:`. Ports are `{{port}}`..`{{port9}}`; null is `{{null}}`. A `file://` URL to the case's own folder is `"file://{{dir}}/..."`, quoted (ADR-0025).
- C# and MCP programs: one short file, `#:package` lines exactly as scaffolded (the versions in
  build/packages.yml, the nuget.org packages a reader installs: ADR-0010); MCP programs start
  hosts by name with `StdioClientTransport` and roots in `SURL_MCP_ROOT` / `CURL_MCP_ROOT`.
- Prose: plain, direct, dry; spell out each acronym once per recipe; `` `name`{apos}s `` not
  `` `name`'s ``; wrap `=>` and `<=` in `` `+...+` ``; no "simply", "just" or exclamation marks.
- Behaviour that differs by platform (WinLDAP, NTLM, SSPI, the TLS library) gets `platforms:` on its
  case and is stated as such; read `facts/platforms.md` first. Only Windows runs locally; CI runs Linux and macOS.
- Portable across Windows, Linux and macOS: CI's Linux is Ubuntu 26.04, whose coreutils are uutils (write `sort -t '='`, not `sort -t=`); BSD `wc` pads its count (use `wc -c < f | tr -d ' '`); `cat`/`ls` exit
  codes differ (use `test`); counts that depend on scheduling (connections opened, retries before a race) are
  claimed as a range or "more than one"; every client call that can hang (HTTP/3, a dropped connection) gets
  `--connect-timeout`/`--max-time` or a cancellation token, so a case fails fast instead of at 60 s.
- A case's `run:` goes through cmd.exe on Windows but a POSIX shell on Linux and macOS: inside `sh -c "..."`,
  a `$` (awk's `$5`, `$?`) is expanded by that outer shell there and not on Windows. Keep `$` out of `sh -c "..."`
  (pass values with `awk -v`, or put the logic in a script file), so a case that passes here also passes in CI.
- A console recipe may run a short `sh` script (a fixture shown with `include::`) when one command will not
  do; its Solution says it needs a POSIX shell (Git Bash on Windows). Prefer single commands.
- Timing: claim ranges or orderings that hold on a loaded machine and a slow CI runner. The first Curl.Api request in a
  process takes about 4 s (one-time set-up, Curl BL-5635): make one untimed warm-up request before any timed case.
- Never change the machine's settings: no certificate stores (certutil, Keychain), firewall, registry, hosts
  file or environment beyond your own shell. If a recipe fails because of machine state, stop and report it.
- Never stop processes you did not start: no `taskkill /IM`, `pkill` or `killall` by name, since other writers' servers run beside yours; stop your own by its process ID; never `timeout N` a surl; never write `> NUL` in Git Bash.

## Done means
`verify.py -q --no-write` passes, `lint.py` is clean for your keys, each recipe has a short
`review.md` (verdict, the build checked against, findings in one line each), and the plan row's
status is `drafted`. Then report in under 150 words: per key, cases passing; program findings
(command, observed, expected); fact sheets you added or changed.
