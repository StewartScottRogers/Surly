# Factory

The unattended production line that writes and maintains the book (ADR-0006). It is policy, not machinery: read the four files in `Policy/` and you know everything it will do.

| Where | What |
|---|---|
| `Policy/Defaults.md` | What the factory decides on its own, and how, when a human would otherwise be asked |
| `Policy/Gates.md` | What a task must pass before it is done |
| `Policy/Lanes.md` | The roles a lane can take and what each may touch |
| `Policy/Done.md` | The definition of done for each kind of task |
| `Faults.yml` | The verifier's judgment of each broken recipe (program or book); `verify.py --program-tasks` files the program's task from it (ADR-0011) |
| `Program-Tasks.yml` | The program tasks filed for broken recipes, written by `verify.py` and committed; a pointer goes when its recipe passes again (ADR-0012) |
| `Decisions-Inbox.md` | Questions the author answers whenever he likes; each answer becomes a revision task |
| `Tasks/` | The board: `Backlog/`, `Doing/`, `Done/`, `Parked/`, one Markdown file per task |
| `Lanes/` | Runtime state of running lanes (not committed) |
| `factory.py` | The runner: takes the next ready task and hands it to the configured agent command |
| `plan_reviews.py` | The planner's review queue: a `review` task for each recipe with no independent review yet; safe to run again |
| `factory.yml` | The agent command, lane count, shift length |

## Run a shift

```
python3 Factory/factory.py --hours 4 --lanes 2
python3 Factory/factory.py --hours 2 --kind review     # a shift of one kind of task only
```

The runner reads `factory.yml`, and for each lane: moves the next ready task from `Backlog/` to `Doing/`, runs the agent command with the task file and `Policy/` as its brief, then (for recipe, revision and review tasks; a review task has only this run) a separate reviewer run, runs the gates in `Policy/Gates.md`, and moves the task to `Done/` or back to `Backlog/` with the failure appended; after two failures (`tries`) it moves it to `Parked/` instead. A review task that sends its recipe back is done, and becomes a revision task. Each task builds only its own recipe's page (`build.py --only`); the whole book is built once when the shift ends. It stops when nothing is ready or the shift ends. It never asks a question.

## Task file

```
# <title>
key: <kebab-case id>
kind: recipe | revision | review | verify | program-task | factory
depends: [<keys>]
status: ready | done | parked
recipe: <recipe key>     # optional: the recipe a recipe, revision or program-task task is about; default its key
## Why
## Acceptance
- [ ] checkable criterion
## Log
- <date> <lane>: what happened, including any default taken
```
