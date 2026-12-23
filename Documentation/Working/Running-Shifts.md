<!-- Copyright (c) 2026 Stewart Rogers. -->
# Running factory shifts: what past shifts taught

`Factory/README.md` says what the factory is. This is how to run it without losing work.

## Starting

- Source the pinned programs first (`Re-pinning.md`, step 4), or every verify gate records "not found".
- Check free memory. Another program's process once grew to 86 GB and took a shift down.
- Start the runner detached from the session. A runner started as a session's background command died with it, and left its agent and servers running with no gates. On Windows: a script that sources the pins and runs `factory.py`, started with `Start-Process bash.exe -WindowStyle Hidden`.
- `factory.py` runs one task at a time. For more, start several runners; each takes the next unclaimed task. Three fitted in 64 GB.
- Run tasks of kind `factory` alone: their scope gate fails on any file changed elsewhere meanwhile.

## Stopping and resuming

- To stop a review loop, stop the loop's shells first and `factory.py` second. The other way round, the loop commits and starts the next shift.
- A shift stopped for lack of memory is not restarted without the author's word. Ask before stopping another session's process; a yes covers that one process.
- Where work stopped is in the Log of the task in `Factory/Tasks/Doing/`.
- If a runner dies during a task: stop its agent and servers, remove the half-written recipe and scratch folders, set its row in `Book/editorial/plan.yml` back to planned, and move the task to `Backlog/` with a Log line.

## Committing a shift

- Stage `git add -A Factory/Tasks` and `git add -u Book Factory`, and new recipe files by name. A shift also edits `Book/references/bibliography.adoc` and `Factory/Decisions-Inbox.md`; leaving those out passes lint here and fails it in CI.
- A parked recipe that is not committed still has links to it from its twins. The local build passes, because the folder is there, and CI fails. Take the links out, and say so in the parked task.
- Python stand-in servers need `ThreadingHTTPServer.server_bind = socketserver.TCPServer.server_bind`, or they never listen on macOS in CI.
