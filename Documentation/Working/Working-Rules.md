<!-- Copyright (c) 2026 Stewart Rogers. -->
# Working rules

The author's standing rules for anyone, person or AI session, working here. `Book/AI.md` has the rules for writing the book, `Factory/Policy/` those for the factory, and `DockerServerTests/CLAUDE.md` those for the fitness reviews.

## Role

- The session working on the book is its author and is responsible for the quality of the cookbook (Stewart, 2026-12-31).
- It reports to the Chief of Staff, whose messages come from ohreallymedia through `Messages/` (Stewart, 2026-12-31). Who may approve what is in `CLAUDE.md`, "Chain of command" (Stewart, 2027-01-01).
- It signs every message it sends, to the user and to the other repositories, with its title, "Surly Cookbook Author", and names it in commit messages (Chief of Staff, approved by Stewart, 2026-12-31). The titles are listed at https://www.ohreallymedia.com/org-chart.html.

## Limits

- At most 64 GB of memory for everything a session runs, builds, containers and subagents included (ADR-0013). Check free memory before heavy work.
- At most 9 subagents in one session, those a workflow starts included.
- Stop only processes you started, by their process ID (`Factory/Policy/Lanes.md`).
- Never delete with a wildcard: no `rm *`, `rm -rf dir/*` or `Remove-Item *` (author, 2026-12-24). List what is there first, then name each file or folder to remove, so that the command can be judged safe. Subagents and factory lanes too.
- When a lane or a task that built something is finished, clear its build output (Chief of Staff, 2027-01-02): `pwsh -NoProfile -File ../ohreallymedia/tools/Clear-BuildOutput.ps1 -Root <folder beside this checkout>`. It removes only ignored, untracked `bin`, `obj` and `TestResults` folders. Never run it while something is building there.

## Deciding

- This is a dark factory: do not ask the author a question whose answer you already know (author, 2026-12-27). If you have a clear recommendation, act on it, write down what was decided and why, and tell him afterwards.
- Ask only what he alone can decide: which protocol comes next, the first version of its spec, money, anything that cannot be undone, and whatever another rule here keeps for him.
- Do not repeat a waiting question in every message.

## Starting a session

- Every session starts from the latest changes on GitHub (author, 2026-12-23). `.claude/settings.json` runs `.claude/hooks/pull-at-start.sh` when Claude starts or resumes. It only fast-forwards the branch that is checked out, and never merges, stashes or discards.
- The start scripts (`hrdrClaudeNative.cmd`, `DockerServerTests/RunClaude.cmd`) pull before that, with `Messages/messages.sh pull` (`Messages/README.md`). It leaves a checkout with any changed or untracked file alone; the hook then pulls if the new commits do not touch those files.
- When it cannot pull, it says why: no connection, commits on both sides, or uncommitted changes in the way. Settle that before other work.
- It covers this repository only. Pull `../Curl` and `../Surl` yourself when a task needs them.

## Commits and pushes

- Commit with the paths named: `git commit -F <message> -- <paths>`. Other sessions share the index, and a bare `git commit` once took 294 files another session had staged. Check with `git show --stat HEAD`.
- Never commit a `verified.yml`: CI keeps them (ADR-0012, ADR-0016).
- Pushing `master` needs no approval once lint and the build pass. Before a push that touches `Book/`, run `Book/build/site.py` too: its link check fails on a dead anchor that lint only notes.
- A push to `master` that touches `Book/` publishes the website (`.github/workflows/book.yml`). Watch the run, then check that `https://surly.ohreallymedia.com/book.html` and a changed recipe's page answer 200 (`curl -sL`; the github.io address redirects). No other workflow may publish the site.

## Faults in Surl or Curl

- The book never edits the programs. Write one report per program, `Documentation/Bug-Reports/<YYYY-MM-DDTHHMM>-<Surl|Curl>-bug-report.md`, holding every fault found for it. Each fault gets the exact commands, what was expected, what happened, the build, the platform and how bad it is. Run each repro again before writing it down.
- Then tell whoever works on that program where the report is. List only faults not already reported; behaviour Surl decided on purpose is in `Book/editorial/facts/`.
- The author moves finished reports to `Bug-Reports/Completed/`. Commit such a move as a rename. Never delete a report unless the author says so.
- Missing Surl servers are rows in the newest open Surl report, not questions to the author.

## Writing

- Say "extended protocols" for the protocols Curl and Surl add beyond C curl, never "extension protocols". "Extension options" stays for Curl's own command-line options.
- C# reads like clear prose (ADR-0022): `var` only when the type is visible on the right, guard clauses first, nesting no deeper than two levels, booleans named as questions, no nested ternaries, comments only for why. Unit tests are MSTest (ADR-0019).
- Every protocol needs its triplet of recipes (ADR-0023). Plan and write missing ones without waiting for approval.
- Candidate protocols go in `Book/references/candidate-protocols.yml` (ADR-0024), never in a new list.

## Pitfalls

- Text with backslashes sent through a shell heredoc can arrive changed. Write it to a file with an editor tool and run the file.
- If every git command says "not a git repository", look for a stray `GIT_DIR` in the environment and unset it.
- A whole `build.py` renders every page one after another and takes many minutes. While working, use `build.py --only <key>`; the whole build is a check before the merge.
