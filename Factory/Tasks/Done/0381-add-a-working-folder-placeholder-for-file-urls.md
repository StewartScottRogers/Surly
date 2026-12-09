# Add a {{dir}} placeholder so a recipe can name a file:// URL
key: add-a-working-folder-placeholder-for-file-urls
kind: factory
depends: []
status: done
## Why
Task 0342 (`file-read-a-local-file-with-curl`) could not be written. A `file://` URL needs an absolute path (`file:data/x`, `file://data/x` and `file://./data/x` all exit 3 against the pinned curl), and the folder a case runs in is a fresh temp directory (`surly-<key>-XXXX`), different on every run and every platform (on this Windows machine it is under `C:\Users\Stewart Rogers\...`, with a space, which curl also refuses unless written `%20`). `recipe.yml` has no placeholder for it: only `{{port}}`..`{{port9}}` and `{{null}}` (`Book/build/recipes.py`, `book_values`, `windows_values`, `posix_values`). A shell trick (`$PWD`, `%CD%`, `pwd -W`) differs per shell, and the case runs through cmd on Windows and a reader's run.sh/run.ps1 through sh and PowerShell. Per `Policy/Defaults.md`, the schema is not improvised around.
Proposal: a placeholder `{{dir}}` for the absolute path of the folder the case runs in, already in the form a `file://` URL takes after `file://` (leading slash, forward slashes, spaces and other reserved characters percent-encoded; on Windows `/C:/Users/...`). `build.py` shows it as `/home/reader/surly` in the book and substitutes the real path in `run.sh` (`$(pwd)`) and `run.ps1`; `verify.py` substitutes the temp root. A recipe then writes `curl file://{{dir}}/data/hello.txt`. Also decide whether `file:///{{null}}` (used by `scp-serve-a-host-certificate`) stays as it is.
## Acceptance
- [x] `{{dir}}` defined in `recipes.py` for the book, Windows and POSIX forms; `lint.py`, `verify.py`, `build.py` honour it
- [x] `run.sh` and `run.ps1` compute it from the script's own folder, so a reader's copy works anywhere
- [x] A decision record (schema version, or an addition to schema 1 and 2)
- [x] `lint.py`, `verify.py` and `build.py` still run on the existing recipes; then task 0342 can go back to Backlog
## Log
- 2026-12-09 lane-1 (author, task 0342): proposed.
- 2026-12-09 11:09 mechanic (interactive, at the author's "do it"): done as proposed. `recipes.py`: `{{dir}}` from `dir_url_path()` in `windows_values`/`posix_values` (given the case's folder), `$PWD` in `book_values`; `verify.py` passes the folder; `build.py` gives `run.ps1` `$surlyDir`, on a line written only when the recipe uses `{{dir}}`, so no existing script changes. ADR-0025; build README and writer guide updated. Tested on a throwaway recipe (removed): verify passed on Windows in a temp folder with a space; run.ps1 printed the file; run.sh printed it under WSL Linux. `file:///{{null}}` left as it is (it names the null device). Task 0342 put back in Backlog.
