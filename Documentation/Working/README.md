<!-- Copyright (c) 2026 Stewart Rogers. -->
# Working on this repository, from any computer

This repository is the only thing that has to survive (ADR-0033). Any computer can be set up from a clone, and any computer can be retired without losing work. Whoever works here, a person or an AI session, keeps it that way.

| File | What it holds |
|---|---|
| `Working-Rules.md` | Standing rules for sessions, and lessons already paid for |
| `Re-pinning.md` | Moving the book to a new Surl or Curl release, step by step |
| `Running-Shifts.md` | Running the factory unattended |
| `Flaky-Recipes.md` | Recipes that failed once and passed on a retry, with the cause if known |
| `Docker-Containers.md` | Containers used while working on the book, and why |
| `In-Progress.md` | Work that is started and not finished: read it first |

## Where a new fact goes

Write it here, or in the document that already covers it, and push it. An AI session's own memory, a chat, a scratch folder and `.rel/` belong to one computer: use them as a cache, never as the only copy. When memory and this repository disagree, the repository is right.

The repository is public. Leave out secrets, personal details, user names in paths and private addresses. Write paths relative to the repository, and other checkouts as siblings (`../Curl`, `../Surl`).

## Start on a new computer

On Windows, `hrdrClaudeNative.cmd` in the repository root installs git, Node.js, Claude Code and asciidoctor, clones the repository and starts Claude. It does not install the rest of this list.

1. Install the tools:

   | Tool | Needed for |
   |---|---|
   | git, GitHub CLI (`gh`) | everything; `gh auth login` once |
   | .NET 10 SDK or later | the C# and agent recipes, and installing the pinned programs |
   | Python 3.12 or later, then `pip install pyyaml pygments segno`. On Windows `python3` may be the Microsoft Store stub: run scripts with `python`, and put a `python3.exe` on `PATH` to verify recipes with a Python stand-in | every script in `Book/build/` and `Factory/` |
   | Node.js, then `npm install -g asciidoctor` | `build.py` |
   | OpenSSL 3.5 or later, `ssh-keygen` | recipes that make certificates and keys |
   | Docker | only `DockerServerTests/` and a few checks |
   | Gource, ffmpeg | only the film; CI renders it on every publish |

2. Clone the three repositories side by side:

   ```
   git clone https://github.com/StewartScottRogers/Surly
   git clone https://github.com/StewartScottRogers/Curl
   git clone https://github.com/StewartScottRogers/Surl
   ```

3. In `Surly`, get the pinned programs and check that the tools work:

   ```
   python3 Book/build/fetch_pins.py --out .rel/pins --surl-src ../Surl --curl-src ../Curl
   source .rel/pins/env.sh
   python3 Book/build/lint.py
   python3 Book/build/verify.py --no-write http-serve-a-small-website
   ```

4. Set git's `user.name` and `user.email`, and commit signing if you use it (`Book/build/README.md`, "Commit signing").
5. Read `In-Progress.md` and carry on.

Personal Claude settings (skills, hooks, output style) belong to the person, not to this repository. What the work itself depends on is in `Working-Rules.md`.

## Retire a computer

Nothing should need rescuing. Check that, in `Surly`, in every checkout `git worktree list` names, and in `Curl` and `Surl`:

1. `git fetch --all`, then `git log --branches --not --remotes --oneline` prints nothing: every commit is pushed.
2. `git stash list` prints nothing.
3. `git status --short` prints nothing you want to keep.
4. No factory shift, CI watcher or other session is still running there.
5. `In-Progress.md` says where each unfinished piece of work stands, and is pushed.
6. Anything an AI session remembered that the next computer needs is in this folder.

Then sign out of GitHub (`gh auth logout`) and delete that computer's signing key from GitHub. `.rel/`, `Book/out/`, `Book/generated/` and every `verified.yml` can be thrown away: scripts make them again.
