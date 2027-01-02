# The session-start pull

`pull-at-start.sh` is the front door that `.claude/settings.json` calls. `pull-tool.sh` does the pulling. They follow ohreallymedia's `Standards/Compatibility.md`.

- Off: the file `%LOCALAPPDATA%\darkfactory\tools-off` (without `LOCALAPPDATA`, `~/.local/share/darkfactory/tools-off`) turns it off. Only the user creates, moves or deletes that file.
- After three failures in a row it stays off until the tool or the host changes, or `darkfactory/surly-pull-at-start.failures` is deleted.
- It needs `bash` to answer at all. Without `bash` the hook fails and Claude Code starts without it.
- Test: `bash .claude/hooks/test-pull-at-start.sh`.
- Back to the release before: `git revert` the commit that changed these files.

## Tested on

| Date | Claude Code | Platform |
|---|---|---|
| 2027-01-01 | 2.1.358 | Windows 11 |
