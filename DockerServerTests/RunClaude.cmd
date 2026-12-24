@echo off
REM  Pull this repository's changes first (Messages\README.md), then start this file again, because the
REM  pull may have replaced it. The brackets make cmd read all of it before the pull. It never stops the launch.
if defined MESSAGES_PULLED goto :messages_pulled
setlocal DisableDelayedExpansion
set "MESSAGES_PULLED=1"
where git >nul 2>nul && if exist "%~dp0..\Messages\messages.sh" (
    git -C "%~dp0." -c "alias.messages=!sh Messages/messages.sh" messages pull
    call "%~f0" %*
    exit /b
)
endlocal
:messages_pulled
set "MESSAGES_PULLED="
setlocal
pushd "%~dp0"
REM Always run the best available coding model. "opus" is a moving alias that Claude
REM Code resolves to the newest Opus release at launch (today: Opus 5.6), so this file
REM does not go stale when a newer model ships. Honour CLAUDE_MODEL if the caller set
REM one (e.g. hrdrClaudeNative.cmd forwards it into the herdr pane), which allows
REM pinning an exact id such as claude-opus-5-6 or claude-sonnet-5-6.
if not defined CLAUDE_MODEL set "CLAUDE_MODEL=opus"
call claude --model %CLAUDE_MODEL% --dangerously-skip-permissions --verbose
popd
endlocal
