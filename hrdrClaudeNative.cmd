@echo off
REM  Pull this repository's changes first (Messages\README.md), then start this file again, because the
REM  pull may have replaced it. The brackets make cmd read all of it before the pull. It never stops the launch.
if defined MESSAGES_PULLED goto :messages_pulled
setlocal DisableDelayedExpansion
set "MESSAGES_PULLED=1"
where git >nul 2>nul && if exist "%~dp0Messages\messages.sh" (
    git -C "%~dp0." -c "alias.messages=!sh Messages/messages.sh" messages pull
    call "%~f0" %*
    exit /b
)
endlocal
:messages_pulled
set "MESSAGES_PULLED="
setlocal DisableDelayedExpansion

REM  Anchor to this script's own folder so every step runs relative to where the
REM  .cmd lives, not the caller's current directory (%~dp0 is that folder, with a
REM  trailing backslash). This makes the launched herdr server and all path
REM  detection deterministic no matter where the script is invoked from.
cd /d "%~dp0"

REM =============================================================================
REM  hrdrClaudeNative.cmd  --  one-file portable Claude-in-herdr dev bootstrap
REM =============================================================================
REM
REM  WHAT THIS IS
REM  ------------
REM  A single, self-contained batch file. Email it to yourself, run it on a bare
REM  Windows machine, and in one execution it stands up a working dev environment
REM  for the Surly project -- no other files required.
REM
REM  It performs these steps, each a no-op if already satisfied:
REM
REM      [1/7] Ensure git            (installs if missing)
REM      [2/7] Ensure Node.js / npm  (installs/updates to the LTS)
REM      [3/7] Ensure Claude Code    (installs/updates via npm, plus ByteRover and asciidoctor)
REM      [4/7] Ensure herdr          (installs/updates the terminal multiplexer)
REM      [5/7] Clone / update repo   (git pull --ff-only on every start)
REM      [6/7] Ensure herdr server   (starts a compatible one if needed)
REM      [7/7] Launch Claude         (as a tracked pane anchored to the repo)
REM
REM  Claude shows up as a tracked "Claude" pane in herdr's sidebar; its live state
REM  (idle / working / blocked) is reported by herdr's native Claude integration
REM  hook. Step [4/7] guarantees both the "claude" and "copilot" integration hooks
REM  are installed, running each install unless status confirms it already is.
REM
REM  WHERE IT RUNS THE REPO FROM
REM  ---------------------------
REM  * Saved in the ROOT of ANY git checkout -> uses that checkout, whatever
REM    repository it belongs to, and pulls its latest changes first. No path in
REM    this file is hard-coded. (It is the script's own folder that counts, not
REM    the caller's current directory.)
REM  * Saved anywhere else (e.g. Downloads) -> clones a fresh copy into
REM    %USERPROFILE%\Surly.
REM
REM  REQUIREMENTS ON A BARE MACHINE
REM  ------------------------------
REM  * Nothing has to be installed first. git and Node.js come from winget (ships
REM    with Windows 10 1809+ / Windows 11) or, without it, straight from their
REM    makers' sites; those installs may raise a UAC prompt. An internet
REM    connection is needed.
REM  * The repo is public, so cloning needs no credentials.
REM  * Claude Code will ask you to sign in on first run -- that cannot be baked in.
REM
REM  CUSTOMISING THE MODEL
REM  ---------------------
REM      setx CLAUDE_MODEL "claude-opus-5-6"
REM  (default below is "opus", a moving alias Claude Code resolves to the newest
REM   Opus release at launch -- today Opus 5.6 -- so this script does not go stale
REM   when a better model ships. Set CLAUDE_MODEL to pin an exact id instead.)
REM
REM  IMPLEMENTATION NOTE
REM  -------------------
REM  Batch has no exceptions, so every fatal condition sets ERRMSG and jumps to the
REM  ":die" handler at the bottom, which prints the message, keeps the window open
REM  (so a double-click user can read it), and exits with code 1.
REM =============================================================================


REM -----------------------------------------------------------------------------
REM  Configuration
REM -----------------------------------------------------------------------------
if not defined CLAUDE_MODEL set "CLAUDE_MODEL=opus"
set "REPO_URL=https://github.com/StewartScottRogers/Surly.git"
set "DEFAULT_REPO_DIR=%USERPROFILE%\Surly"
REM  The herdr workspace Claude always opens in. Step 7 reuses the workspace with
REM  this label, or creates it when none exists yet.
set "HERDR_WORKSPACE_LABEL=Surly"

REM  Decide which checkout to use. %~dp0 is the folder this script lives in (with a
REM  trailing backslash, which we strip so the path quotes cleanly later). If that
REM  folder is any git checkout we use it in place -- nothing here is tied to one
REM  project -- otherwise we fall back to the clone location and clone in step 5.
set "SELF_DIR=%~dp0"
if "%SELF_DIR:~-1%"=="\" set "SELF_DIR=%SELF_DIR:~0,-1%"
set "REPO_DIR=%DEFAULT_REPO_DIR%"
if exist "%SELF_DIR%\.git" set "REPO_DIR=%SELF_DIR%"

REM  winget installs git and Node.js when they are missing. Locate it once; a blank
REM  WINGET means "not available", and :download_tool then fetches them directly.
set "WINGET="
where winget >nul 2>nul && set "WINGET=winget"


REM -----------------------------------------------------------------------------
REM  [1/7]  Ensure git  (needed to clone the repo)
REM -----------------------------------------------------------------------------
REM  Prefer git on PATH; otherwise try its default install location. Only if both
REM  miss do we install it, then look again (a fresh winget install does not update
REM  THIS session's PATH, so we must probe the known path directly).
echo [1/7] Checking for git ...
set "GIT="
where git >nul 2>nul && set "GIT=git"
if not defined GIT if exist "%ProgramFiles%\Git\cmd\git.exe" set "GIT=%ProgramFiles%\Git\cmd\git.exe"
if defined GIT goto :git_ready

echo       git not found - installing ...
if defined WINGET winget install -e --id Git.Git --silent --accept-package-agreements --accept-source-agreements
REM  A fresh winget install does not refresh THIS session's PATH, so extend it to
REM  git's install dir and then locate git (by PATH lookup, or the known path).
set "PATH=%PATH%;%ProgramFiles%\Git\cmd"
where git >nul 2>nul && set "GIT=git"
if not defined GIT if exist "%ProgramFiles%\Git\cmd\git.exe" set "GIT=%ProgramFiles%\Git\cmd\git.exe"
if defined GIT goto :git_ready
call :download_tool git
where git >nul 2>nul && set "GIT=git"
if not defined GIT if exist "%ProgramFiles%\Git\cmd\git.exe" set "GIT=%ProgramFiles%\Git\cmd\git.exe"

:git_ready
if not defined GIT (
    set "ERRMSG=git could not be installed or located. Install Git for Windows from git-scm.com, then retry."
    goto :die
)
REM  npm calls git itself: byterover-cli has dependencies that come from GitHub.
set "PATH=%PATH%;%ProgramFiles%\Git\cmd"


REM -----------------------------------------------------------------------------
REM  [2/7]  Ensure Node.js / npm  (needed to install Claude Code)
REM -----------------------------------------------------------------------------
REM  NPM always holds the FULL path to npm.cmd: calling a quoted bare "npm" makes
REM  npm's own .cmd shim resolve npm-cli.js against the current folder and fail.
echo [2/7] Checking for Node.js / npm ...
set "NPM="
for /f "delims=" %%N in ('where npm.cmd 2^>nul') do if not defined NPM set "NPM=%%N"
if not defined NPM if exist "%ProgramFiles%\nodejs\npm.cmd" set "NPM=%ProgramFiles%\nodejs\npm.cmd"
if defined NPM goto :node_update

echo       Node.js not found - installing ...
if defined WINGET winget install -e --id OpenJS.NodeJS.LTS --silent --accept-package-agreements --accept-source-agreements
REM  Extend PATH to Node's install dir (winget will not refresh it this session),
REM  then locate npm (by PATH lookup, or the known path).
set "PATH=%PATH%;%ProgramFiles%\nodejs"
for /f "delims=" %%N in ('where npm.cmd 2^>nul') do if not defined NPM set "NPM=%%N"
if not defined NPM if exist "%ProgramFiles%\nodejs\npm.cmd" set "NPM=%ProgramFiles%\nodejs\npm.cmd"
if defined NPM goto :node_ready
call :download_tool node
for /f "delims=" %%N in ('where npm.cmd 2^>nul') do if not defined NPM set "NPM=%%N"
if not defined NPM if exist "%ProgramFiles%\nodejs\npm.cmd" set "NPM=%ProgramFiles%\nodejs\npm.cmd"
goto :node_ready

:node_update
REM  Node.js is present: bring it up to the LTS release winget offers. Best-effort:
REM  offline, or without winget, the installed copy is kept. Two cases are left alone:
REM  * a Node.js that is not in %ProgramFiles%\nodejs (nvm, Volta, ...), because its
REM    own tool manages it;
REM  * a Node.js that is running, unless you answer Y: the update has to stop it,
REM    and with it the MCP servers of other open Claude sessions (they come back when
REM    those sessions are restarted). No answer in 30 seconds means N, and the next
REM    launch asks again.
REM  The first x.y.z in winget's output is the version, whatever its language.
REM  The check exits with 10 only when the installed version is older.
if not defined WINGET goto :node_ready
if not exist "%ProgramFiles%\nodejs\node.exe" goto :node_ready
winget show -e --id OpenJS.NodeJS.LTS --source winget --accept-source-agreements --disable-interactivity 2>nul | "%ProgramFiles%\nodejs\node.exe" -e "const m = require('fs').readFileSync(0, 'utf8').match(/\d+\.\d+\.\d+/); if (!m) { console.log('      could not check for a newer Node.js; keeping ' + process.version); process.exit(0) } const a = process.versions.node.split('.').map(Number), b = m[0].split('.').map(Number); const d = a[0] - b[0] || a[1] - b[1] || a[2] - b[2]; console.log('      Node.js ' + process.version + ' installed, latest LTS is v' + m[0]); process.exit(d < 0 ? 10 : 0)"
if not "%ERRORLEVEL%"=="10" goto :node_ready
"%SystemRoot%\System32\tasklist.exe" /nh /fi "IMAGENAME eq node.exe" 2>nul | "%SystemRoot%\System32\find.exe" /i "node.exe" >nul
if errorlevel 1 goto :node_install_update
echo       Node.js is in use, most likely by the MCP servers of open Claude sessions.
"%SystemRoot%\System32\choice.exe" /c YN /t 30 /d N /m "      Stop those Node.js programs and update now"
if not "%ERRORLEVEL%"=="1" (
    echo       Node.js update postponed to the next launch
    goto :node_ready
)
powershell -NoProfile -Command "Get-Process node -ErrorAction SilentlyContinue | Where-Object Path -eq (Join-Path $env:ProgramFiles 'nodejs\node.exe') | Stop-Process -Force"

:node_install_update
echo       updating Node.js via winget ...
winget install -e --id OpenJS.NodeJS.LTS --source winget --silent --accept-package-agreements --accept-source-agreements
if errorlevel 1 echo       warning: the Node.js update did not complete; continuing
if exist "%ProgramFiles%\nodejs\node.exe" for /f "delims=" %%V in ('"%ProgramFiles%\nodejs\node.exe" --version') do echo       Node.js is now %%V

:node_ready
if not defined NPM (
    set "ERRMSG=npm could not be installed or located. Install Node.js LTS from nodejs.org, then retry."
    goto :die
)

REM  Put Node and the npm global-bin directory on THIS session's PATH. This matters
REM  twice over: `claude` resolves here, and it also resolves inside the herdr
REM  server (and its panes) that we launch later, because a freshly started server
REM  inherits this console's environment.
set "PATH=%PATH%;%ProgramFiles%\nodejs;%APPDATA%\npm"


REM -----------------------------------------------------------------------------
REM  [3/7]  Ensure Claude Code  (npm global package), then update it
REM -----------------------------------------------------------------------------
REM  Missing  -> install. Present -> best-effort update (an offline failure is
REM  swallowed so the launch still proceeds on the version already installed).
echo [3/7] Checking for Claude Code ...
where claude >nul 2>nul
if not errorlevel 1 goto :claude_update

echo       installing Claude Code via npm ...
call "%NPM%" install -g @anthropic-ai/claude-code
set "NPM_RC=%ERRORLEVEL%"
if not "%NPM_RC%"=="0" (
    set "ERRMSG=npm could not install Claude Code (exit code %NPM_RC%). Check your network connection and npm's output above, then retry."
    goto :die
)
goto :claude_ready

:claude_update
echo       updating Claude Code ...
call claude update 2>nul

:claude_ready
REM  The command typed into the pane in the last step. In PowerShell a bare "claude"
REM  picks npm's claude.ps1, which a new PC's default script policy refuses to run;
REM  claude.cmd always runs. A Claude Code without the npm shim is just "claude".
set "CLAUDE_CMD=claude"
where claude.cmd >nul 2>nul && set "CLAUDE_CMD=claude.cmd"

REM  ByteRover (npm byterover-cli, command "brv") gives Claude a persistent memory
REM  through its MCP server, "brv mcp". It replaces the older @byterover/cipher
REM  server. Install it globally when missing, and update it only when npm has a
REM  newer release: reinstalling while a "brv mcp" is running can fail half-way on
REM  locked files, so it is not reinstalled on every launch (offline, the installed
REM  copy is kept). Then make Claude Code's user-scope MCP list name "byterover" as
REM  "cmd /c brv mcp" -- the same entry the Surl launcher writes, so the two never
REM  overwrite each other -- and drop any "cipher" entry left from before. Node, not
REM  PowerShell, reads ~/.claude.json for the check (Windows PowerShell's
REM  ConvertFrom-Json rejects its keys that differ only in case), and the entries
REM  are rewritten only when they differ. ByteRover asks you to sign in
REM  ("brv login") on first use -- that cannot be baked in.
echo       checking ByteRover (byterover-cli) ...
set "BRV_PKG=%APPDATA%\npm\node_modules\byterover-cli"
if not exist "%BRV_PKG%\package.json" goto :brv_install
set "BRV_HAVE="
set "BRV_LATEST="
for /f "usebackq delims=" %%V in (`node -p "require(process.env.BRV_PKG + '/package.json').version" 2^>nul`) do set "BRV_HAVE=%%V"
for /f "usebackq delims=" %%V in (`call "%NPM%" view byterover-cli version 2^>nul`) do set "BRV_LATEST=%%V"
if not defined BRV_LATEST goto :brv_register
if "%BRV_HAVE%"=="%BRV_LATEST%" goto :brv_register
:brv_install
echo       installing / updating byterover-cli ^(this can take several minutes^) ...
call "%NPM%" install -g byterover-cli@latest --no-fund --no-audit --loglevel=error >nul 2>nul
if not exist "%BRV_PKG%\package.json" (
    echo       warning: byterover-cli could not be installed; continuing without it
    goto :brv_ready
)
:brv_register
node -e "let m = {}; try { m = require(process.env.USERPROFILE + '/.claude.json').mcpServers || {} } catch (e) {} const s = m.byterover; process.exit(!m.cipher && s && s.command === 'cmd' && JSON.stringify(s.args) === JSON.stringify(['/c', 'brv', 'mcp']) ? 0 : 1)"
if not errorlevel 1 (
    echo       ByteRover MCP server already registered
    goto :brv_ready
)
echo       registering the ByteRover MCP server with Claude Code ...
call claude mcp remove cipher -s user >nul 2>nul
call claude mcp remove byterover -s user >nul 2>nul
call claude mcp add -s user byterover -- cmd /c brv mcp

:brv_ready

REM  The book build (Book/build/build.py) needs one Node.js package, asciidoctor.
REM  Launching Claude does not depend on it, so a failure here only warns.
if exist "%APPDATA%\npm\asciidoctor.cmd" goto :asciidoctor_ready
echo       installing asciidoctor via npm ...
call "%NPM%" install -g asciidoctor --no-fund --no-audit --loglevel=error
if errorlevel 1 echo       warning: asciidoctor could not be installed; continuing without it
:asciidoctor_ready



REM -----------------------------------------------------------------------------
REM  [4/7]  Ensure herdr, update it, and install its Claude integration hook
REM -----------------------------------------------------------------------------
REM  Locate herdr on PATH first, then at its default install location. If missing,
REM  run the official Windows installer (a PowerShell script that drops versioned
REM  binaries under %USERPROFILE%\.herdr and points %LOCALAPPDATA%\Programs\Herdr\
REM  bin at the current one), then probe the known path again.
echo [4/7] Checking for herdr ...
set "HERDR="
where herdr >nul 2>nul && set "HERDR=herdr"
if not defined HERDR if exist "%LOCALAPPDATA%\Programs\Herdr\bin\herdr.exe" set "HERDR=%LOCALAPPDATA%\Programs\Herdr\bin\herdr.exe"
if defined HERDR goto :herdr_ready

echo       herdr not found - installing ...
powershell -ExecutionPolicy Bypass -NoProfile -Command "irm https://herdr.dev/install.ps1 | iex"
where herdr >nul 2>nul && set "HERDR=herdr"
if not defined HERDR if exist "%LOCALAPPDATA%\Programs\Herdr\bin\herdr.exe" set "HERDR=%LOCALAPPDATA%\Programs\Herdr\bin\herdr.exe"

:herdr_ready
if not defined HERDR (
    set "ERRMSG=herdr could not be installed or located. Install it from herdr.dev, or add its bin directory to PATH, then retry."
    goto :die
)

REM  Keep herdr current (best-effort; ignore failures on an offline/pinned box).
echo       updating herdr ...
"%HERDR%" update 2>nul

REM  Guarantee both native integration hooks are installed -- "claude" so the pane
REM  reports Claude's state in the sidebar, and "copilot" alongside it. Each is
REM  ensured idempotently: we install unless `integration status` EXPLICITLY reports
REM  that hook as already installed, so any uncertainty (unreadable status, changed
REM  wording) errs on the side of running the install rather than skipping it. An
REM  already-installed hook that status confirms is left untouched (no needless churn).
call :ensure_integration claude
call :ensure_integration copilot


REM -----------------------------------------------------------------------------
REM  [5/7]  Clone or update the repo
REM -----------------------------------------------------------------------------
REM  Every start begins with the latest changes from the remote, in whichever
REM  checkout is used. The pull only fast-forwards: git refuses when it would
REM  overwrite uncommitted work or when both sides have commits, and offline it
REM  fails. Then we warn and start anyway; Claude's own start hook
REM  (.claude\hooks\pull-at-start.sh) tells Claude why.
echo [5/7] Preparing the repository ...
if exist "%REPO_DIR%\.git" goto :repo_update

echo       cloning into "%REPO_DIR%" ...
"%GIT%" clone "%REPO_URL%" "%REPO_DIR%"
if errorlevel 1 (
    set "ERRMSG=could not clone %REPO_URL%. Check your network connection and retry."
    goto :die
)
goto :repo_ready

:repo_update
echo       pulling the latest changes ...
set "PULL_FROM="
for /f "delims=" %%H in ('call "%GIT%" -C "%REPO_DIR%" rev-parse HEAD 2^>nul') do set "PULL_FROM=%%H"
REM  The pull can replace this very file, and cmd reads a script from disk while it
REM  runs, so it would carry on at the wrong place in the new one. cmd reads a whole
REM  ( ) block before running it, so inside one we can still start the new file.
(
    "%GIT%" -C "%REPO_DIR%" pull --ff-only || echo       WARNING: could not pull, so this copy may be old. Starting anyway.
    if /I "%SELF_DIR%"=="%REPO_DIR%" if defined PULL_FROM if not defined LAUNCHER_RESTARTED "%GIT%" -C "%REPO_DIR%" diff --quiet %PULL_FROM% HEAD -- "%~nx0" || (
        echo       this launcher was updated - starting the new one ...
        set "LAUNCHER_RESTARTED=1"
        "%~f0" %*
    )
)

:repo_ready
if not exist "%REPO_DIR%\.git" (
    set "ERRMSG=no repo checkout found at %REPO_DIR%."
    goto :die
)

REM  List the messages from the linked repositories (Messages\README.md). This never stops the launch.
REM  Delayed expansion is off for it, because it would swallow the "!" that makes git run its own shell.
setlocal DisableDelayedExpansion
if exist "%REPO_DIR%\Messages\messages.sh" "%GIT%" -C "%REPO_DIR%" -c "alias.messages=!sh Messages/messages.sh" messages check
endlocal


REM -----------------------------------------------------------------------------
REM  [6/7]  Ensure a COMPATIBLE herdr server is running to host the pane
REM -----------------------------------------------------------------------------
REM  A server from an older herdr build still answers "status: running" but also
REM  "private_protocol_compatible: no" (its wire protocol is older than this
REM  client's). Every pane/agent API call against such a server fails with
REM  protocol_mismatch, so we treat "running but not compatible" as not-ready: stop
REM  it here, then fall through to start a fresh one on the current build.
REM
REM  We match private_protocol_compatible specifically, NOT a bare "compatible: yes".
REM  findstr /C: is a substring match and the status output also carries an
REM  "endpoint_compatible:" line, so a bare pattern would match that instead and a
REM  server with a stale private protocol would sail through the check.
echo [6/7] Ensuring a herdr server is running ...
set "SRV_RUNNING="
set "SRV_COMPAT="
"%HERDR%" status server 2>nul | findstr /I /C:"status: running" >nul && set "SRV_RUNNING=1"
"%HERDR%" status server 2>nul | findstr /I /C:"private_protocol_compatible: yes" >nul && set "SRV_COMPAT=1"
if defined SRV_RUNNING if defined SRV_COMPAT goto :server_ready

if defined SRV_RUNNING if not defined SRV_COMPAT (
    echo       restarting outdated herdr server ^(protocol mismatch^) ...
    "%HERDR%" server stop >nul 2>nul
)

echo       starting a herdr session ...
start "herdr" "%HERDR%"
set "STARTED_HERDR=1"

REM  Wait (up to ~20s) for the server to accept API calls. "Ready" means both the
REM  server reports running AND `pane list` returns a pane, i.e. the session is
REM  fully up rather than merely mid-boot.
for /l %%i in (1,1,20) do (
    "%HERDR%" status server 2>nul | findstr /I /C:"status: running" >nul
    if not errorlevel 1 (
        "%HERDR%" pane list 2>nul | findstr /I /C:"pane_id" >nul
        if not errorlevel 1 goto :server_ready
    )
    REM  ping, not timeout: timeout aborts instantly when stdin is redirected,
    REM  which would burn all 20 tries in well under a second.
    ping -n 2 127.0.0.1 >nul
)
set "ERRMSG=herdr did not become ready in time."
goto :die


REM -----------------------------------------------------------------------------
REM  [7/7]  Launch Claude as a tracked pane inside herdr
REM -----------------------------------------------------------------------------
:server_ready
echo [7/7] Launching Claude in herdr ...

REM  Choose a friendly, incrementing tab label ("Claude", "Claude 2", ...) by
REM  counting the claude agents herdr already tracks. The agent itself is
REM  identified by detection (herdr's integration hook), not by this label, so the
REM  label is display-only. PowerShell parses herdr's JSON API output for the count.
REM  Every value handed to PowerShell here and below is read from the environment
REM  ($env:HERDR, $env:REPO_DIR, ...) rather than pasted into a quoted string, so a
REM  path or label containing an apostrophe cannot end the string early.
set "CLAUDE_COUNT=0"
for /f "usebackq delims=" %%N in (`powershell -NoProfile -Command "@((& $env:HERDR agent list | ConvertFrom-Json).result.agents | Where-Object { $_.agent -eq 'claude' }).Count"`) do set "CLAUDE_COUNT=%%N"
set /a LABEL_N=CLAUDE_COUNT+1
REM  Put the containing folder's name in the tab caption so Claude tabs opened on
REM  different checkouts/folders are easy to tell apart. %%~nxI is the last path
REM  component of REPO_DIR (the tab's --cwd), i.e. the folder name.
for %%I in ("%REPO_DIR%") do set "REPO_NAME=%%~nxI"
if "%LABEL_N%"=="1" (set "AGENT_LABEL=Claude - %REPO_NAME%") else (set "AGENT_LABEL=Claude %LABEL_N% - %REPO_NAME%")

REM  Create the pane that will host Claude. Newer herdr (protocol 17+) redesigned
REM  the launch flow: `agent start` now attaches to an EXISTING pane by id, and the
REM  cwd/env options moved onto pane/tab creation. So we create a labelled tab
REM  anchored to the repo (with CLAUDE_MODEL forwarded into its environment) and
REM  read the new pane's id out of the JSON response.
REM
REM  The tab always goes into the workspace labelled HERDR_WORKSPACE_LABEL
REM  ("Surly"), never into whichever workspace happens to be focused. If that
REM  workspace does not exist yet it is created, and its own first tab hosts
REM  Claude (renamed to the agent label) so no empty tab is left behind. Either
REM  way the workspace is then focused so Claude is on screen.
set "PANE_ID="
for /f "usebackq delims=" %%P in (`powershell -NoProfile -Command "$ws = @((& $env:HERDR workspace list | ConvertFrom-Json).result.workspaces | Where-Object { $_.label -eq $env:HERDR_WORKSPACE_LABEL })[0]; if ($ws) { $r = (& $env:HERDR tab create --workspace $ws.workspace_id --cwd $env:REPO_DIR --env ('CLAUDE_MODEL=' + $env:CLAUDE_MODEL) --label $env:AGENT_LABEL --focus | ConvertFrom-Json).result } else { $r = (& $env:HERDR workspace create --cwd $env:REPO_DIR --env ('CLAUDE_MODEL=' + $env:CLAUDE_MODEL) --label $env:HERDR_WORKSPACE_LABEL --focus | ConvertFrom-Json).result; & $env:HERDR tab rename $r.tab.tab_id $env:AGENT_LABEL | Out-Null }; & $env:HERDR workspace focus $r.root_pane.workspace_id | Out-Null; $r.root_pane.pane_id"`) do set "PANE_ID=%%P"
if not defined PANE_ID (
    set "ERRMSG=herdr could not create a pane for Claude."
    goto :die
)

REM  Start Claude by TYPING its command into the pane's shell. We deliberately do
REM  not use `agent start --kind claude`: on Windows that spawns the agent via
REM  PowerShell's Start-Process, which cannot execute the npm `claude.cmd` shim
REM  ("%1 is not a valid Win32 application"). Typing the command runs Claude through
REM  the shell exactly as a human would, and herdr's integration hook then detects
REM  it and tracks the pane. These are the flags the old RunClaude.cmd used, now
REM  inlined so no companion file is needed.
REM
REM  wait-output first blocks until the pane's shell prints a prompt (a ">"), so we
REM  do not fire keystrokes into a shell that has not finished starting.
"%HERDR%" pane wait-output "%PANE_ID%" --match ">" --timeout 15000 >nul 2>nul
REM  `pane run` sends the text and Enter in one call, so a single errorlevel check
REM  covers the whole launch (send-text + send-keys left send-text unchecked).
"%HERDR%" pane run "%PANE_ID%" "%CLAUDE_CMD% --model %CLAUDE_MODEL% --dangerously-skip-permissions --verbose"
if errorlevel 1 (
    set "ERRMSG=herdr could not launch Claude in the pane."
    goto :die
)


REM -----------------------------------------------------------------------------
REM  Done -- attach this console to the herd, unless we opened a new window for it
REM -----------------------------------------------------------------------------
REM  If we started the server ourselves it came up in its own new window, so there
REM  is nothing to attach here -- just point the user at that window and exit. If a
REM  server was already running, we attach this console to it so Claude is right in
REM  front of the user (detach later with the herdr prefix, Ctrl+B then d).
REM  The label is echoed outside any ( ) block: a folder name containing ")" would
REM  otherwise close the block early.
if not defined STARTED_HERDR goto :attach
echo.
echo %AGENT_LABEL% is running in the new herdr window - switch to it.
endlocal
exit /b 0

:attach
echo.
echo Attaching to the herd ^(detach with the herdr prefix, Ctrl+B then d^) ...
"%HERDR%"
endlocal
exit /b 0


REM -----------------------------------------------------------------------------
REM  Fatal-error handler (reached only via "goto :die" with ERRMSG set)
REM -----------------------------------------------------------------------------
:die
echo.
echo ERROR: %ERRMSG%
echo.
pause
endlocal
exit /b 1


REM -----------------------------------------------------------------------------
REM  :ensure_integration <name>  --  guarantee `herdr integration install <name>`
REM  has run. Skips the install ONLY when `integration status` explicitly reports
REM  that hook as present; every other outcome (not installed, unknown, unreadable
REM  status) falls through to the install, which herdr treats as idempotent.
REM
REM  herdr words a present hook as "<name>: current (vN)" and only says "installed"
REM  in older builds, so we accept BOTH spellings -- findstr treats several /C:
REM  patterns as an OR. Each regex is "<name>:" + optional spaces + the word, so the
REM  "<name>: not installed" line does NOT satisfy it (the "not" breaks the match).
REM -----------------------------------------------------------------------------
:ensure_integration
"%HERDR%" integration status 2>nul | findstr /I /R /C:"%~1: *current" /C:"%~1: *installed" >nul
if not errorlevel 1 (
    echo       herdr %~1 integration already installed
    goto :eof
)
echo       installing herdr %~1 integration hook ...
"%HERDR%" integration install %~1
goto :eof


REM -----------------------------------------------------------------------------
REM  :download_tool <node or git>  --  install without winget, from the maker's own site
REM
REM  Downloads the newest Node.js LTS installer (nodejs.org) or the newest Git for
REM  Windows installer (its GitHub releases) into a new temp folder, runs it silently
REM  only if its digital signature is valid, and deletes the folder. Windows asks
REM  for admin approval. The caller looks for the tool afterwards, so a failure here
REM  only prints its reason. PSModulePath is cleared so that Windows PowerShell finds
REM  its own modules even when this script was started from PowerShell 7.
REM -----------------------------------------------------------------------------
:download_tool
setlocal
set "PSModulePath="
set "DL_TOOL=%~1"
echo       downloading the %~1 installer ...
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'; [Net.ServicePointManager]::SecurityProtocol = 'Tls12'; $dir = Join-Path $env:TEMP ('hrdr-' + [guid]::NewGuid()); try { $arm = $env:PROCESSOR_ARCHITECTURE -eq 'ARM64'; if ($env:DL_TOOL -eq 'node') { $all = Invoke-RestMethod 'https://nodejs.org/dist/index.json'; $v = ($all | Where-Object { $_.lts } | Select-Object -First 1).version; $url = 'https://nodejs.org/dist/' + $v + '/node-' + $v + '-' + $(if ($arm) { 'arm64' } else { 'x64' }) + '.msi' } else { $rel = Invoke-RestMethod 'https://api.github.com/repos/git-for-windows/git/releases/latest'; $want = $(if ($arm) { '^Git-[\d.]+-arm64\.exe$' } else { '^Git-[\d.]+-64-bit\.exe$' }); $url = @($rel.assets | Where-Object { $_.name -match $want })[0].browser_download_url }; New-Item -ItemType Directory $dir | Out-Null; $file = Join-Path $dir (Split-Path $url -Leaf); Write-Host ('      ' + $url); Invoke-WebRequest $url -OutFile $file -UseBasicParsing; $sig = Get-AuthenticodeSignature $file; if ($sig.Status -ne 'Valid') { throw ('bad signature: ' + $sig.Status) }; if ($env:DL_TOOL -eq 'node') { $exe = 'msiexec.exe'; $arg = '/i ' + [char]34 + $file + [char]34 + ' /qn /norestart' } else { $exe = $file; $arg = '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' }; $p = Start-Process $exe -ArgumentList $arg -Verb RunAs -Wait -PassThru; if ($p.ExitCode -notin 0, 3010) { throw ('installer exit code ' + $p.ExitCode) } } catch { Write-Host ('      download or install failed: ' + $_); exit 1 } finally { if (Test-Path $dir) { Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue } }"
endlocal
goto :eof
