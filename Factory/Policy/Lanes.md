# Lanes: the roles

A lane is one agent run on one task. The runner tells it its role; the role says what it may touch.

| Role | Takes | May change | Must not |
|---|---|---|---|
| author | recipe, revision | The recipe's folder, the bibliography, a chapter or part file it creates | Any other recipe; `verified.yml`; anything under `Factory/` |
| reviewer | a recipe another lane finished (the runner starts it, after the author's run), and review tasks | `review.md` beside the recipe; minor fixes it lists there | The specification's cases (it may add a case it finds missing, and must say so) |
| verifier | verify | `verified.yml` of every recipe (through verify.py); `Faults.yml`, its judgment of each broken recipe; new verify, revision and program tasks on the boards (program tasks through `verify.py --program-tasks`, which records them in `Program-Tasks.yml`, ADR-0011 and ADR-0012) | Any prose |
| planner | the board, when `Backlog/` runs low | New tasks in `Backlog/`, from the Surl and Curl documentation and from the inbox answers; review tasks through `Factory/plan_reviews.py` | Any task in `Doing/` |
| mechanic | factory | `Factory/`, `Book/build/`, the templates; the decision records | Any recipe |

Each agent signs its Log entry, review and report with its title, and names it in a commit message: Surly Lane Author, Surly Lane Reviewer, Surly Lane Verifier, Surly Lane Planner, Surly Factory Mechanic. A fitness review is signed Surly Fitness Reviewer.

Every role reads `Book/AI.md` and `Policy/` first and writes its Log entry last. A reviewer is always a fresh run that has not seen the author's run. Roles may propose changes to their own instructions as factory tasks; they may not change them in the same run.

## Processes: stop only your own, by PID

The runner (`factory.py`) is a `python.exe`, and other lanes and other sessions run `surl`, `curl`, `python`, `pwsh` and `dotnet` on the same machine. Never stop a process by its name: no `taskkill /IM`, `Stop-Process -Name`, `pkill`, `killall`, `Get-Process <name> | Stop-Process`. On 2026-12-10 and 2026-12-11, lanes that did so stopped other lanes' servers and twice stopped the runner mid-shift, which left a half-written recipe and an orphaned lane behind.

- Note the PID of every server, stand-in or probe you start (`$!` in sh, `-PassThru` in PowerShell), and stop only those PIDs, with their child processes (`taskkill /PID <pid> /T /F`).
- Prefer letting `verify.py` start and stop servers: it already stops exactly its own.
- A port held by a process you did not start is not yours: pick another port.

## Deleting: name each file

Never delete with a wildcard: no `rm *`, `rm -rf dir/*` or `Remove-Item *` (author, 2026-12-24). List what is there first, then name each file or folder in the command. Delete only what this run made.

## Memory: 64 GB for the whole factory

Everything the factory runs at once uses at most 64 GB of memory in total (ADR-0013). That includes the runner, every lane and reviewer run, and everything they start: builds, `verify.py`, test servers, Docker containers and any subagents. Each lane's share is 64 GB divided by `lanes` in `factory.yml`.

- Before a heavy command (a whole-book verify, a `dotnet` build or test, a container), check the machine's free memory. If the command would push the total past 64 GB, run it smaller: fewer parallel jobs (`dotnet build -m:1`), one case at a time, or a container with `--memory` set to the lane's share.
- Never stop or slow another lane's processes to make room.
- If the task cannot be done within the lane's share, park it: write the memory you measured in the Log and open a factory task proposing the change, such as fewer lanes or a smaller step.
