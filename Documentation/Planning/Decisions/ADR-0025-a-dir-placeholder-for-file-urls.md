# ADR-0025: A {{dir}} placeholder for file:// URLs

## Status

Accepted, 2026-12-09, by the author ("do it", for factory task 0381). An addition to schemas 1 and 2: no recipe that does not use it changes.

## Context

Task 0342 (`file-read-a-local-file-with-curl`, ADR-0023) could not be written. A `file://` URL needs an absolute path: the pinned curl refuses `file:data/x`, `file://data/x` and `file://./data/x` with exit 3. But a case runs in a fresh temporary folder, different on every run and every platform, and on this Windows machine its path has a space in it, which curl refuses unless it is written `%20`. `recipe.yml` had placeholders only for ports (`{{port}}` to `{{port9}}`) and the null device (`{{null}}`).

## Decision

1. **`{{dir}}` is the absolute path of the folder a case runs in, in the form a `file://` URL takes after `file://`.** A recipe writes `curl "file://{{dir}}/data/hello.txt"`, quoted.
2. **`verify.py` gives the real folder.** The path is made absolute and written with forward slashes. On Windows a slash goes before the drive (`/C:/Users/...`). Spaces and other reserved characters are percent-encoded.
3. **The book and `run.sh` show `$PWD`**, which a POSIX shell expands to the folder the reader runs in.
4. **`run.ps1` computes `$surlyDir`** from its own folder, in the same form as item 2, on a line it writes only when the recipe uses `{{dir}}`. The existing scripts are unchanged.
5. **Use it in case and seed commands.** `setup:` lines in `run.ps1` run through `cmd`, where `$surlyDir` is not expanded.

## Consequences

- Task 0342 and its two twins can be written; 0342 goes back to Backlog.
- Tested on a throwaway recipe, then removed. `verify.py` passed on Windows in a temporary folder whose path has a space in it. `run.ps1` printed the file. `run.sh` printed it under Linux (WSL). Under Git Bash on Windows, `run.sh` does not work, because `$PWD` there is `/z/...`, which the Windows curl cannot read. `run.sh` is for Linux and macOS.
- `file:///{{null}}` in `scp-serve-a-host-certificate` stays as it is: it names the null device, not the case's folder.
