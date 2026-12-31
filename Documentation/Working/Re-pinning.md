<!-- Copyright (c) 2026 Stewart Rogers. -->
# Re-pinning: moving the book to a new release

Start a re-pin without asking when Surl or Curl publishes a numbered release (`v*`) and its packages are on nuget.org (ADR-0010). Never pin Curl's rolling `preview`. Ask first only when it would rewrite many claims to behaviour that looks like a regression.

1. **Branch**: work on `verify-run/<name>`, in a worktree of its own. A push to such a branch runs CI on Linux, macOS and Windows.
2. **Check nuget.org**: `dotnet tool install` reads the registration index (`https://api.nuget.org/v3/registration5-gz-semver2/<package>/<version>.json`, lower case). The per-platform `surly.curl.*` packages can appear 20 minutes after the others.
3. **Pins**: put the release's full commits in `Book/build/pins.yml`, and run `Book/build/pin.py <package> <version>` for each `Surly.*` package in `Book/build/packages.yml`.
4. **Programs**: `python3 Book/build/fetch_pins.py --out .rel/<name> --surl-src ../Surl --curl-src ../Curl`, then `source .rel/<name>/env.sh`.
5. **Derived files**: `python3 Book/build/api_extract.py` and `python3 Book/build/curl_needed.py`; lint and the build stop until both are done. Then `python3 Book/build/build.py`, which rewrites every `mcp.json`, `run.sh` and `run.ps1`: `pin.py` does not touch them.
6. **Lint, commit, push the branch**, and let CI verify. Verify locally only to diagnose a failure: `verify.py --no-write <key>`.
7. **Read the results**: `gh run download <run> -n verified-<os>-latest-<shard>` and look in `verify.log` for `: broken`. Run a broken recipe alone, twice, before calling it a regression. Then fix the recipe or report the program (`Working-Rules.md`).
8. **New protocols**: `python3 Book/build/coverage.py` lists any without a triplet (ADR-0023). Then take out of `Book/references/candidate-protocols.yml` every entry the release now has (ADR-0024).
9. **Merge** when nothing is broken but faults already reported, run `site.py`, push, and check the website. Keep the results: the website takes them from the newest verify run with the same pins, and marks a recipe changed since that run as a draft.

## Known traps

- The website takes its counts from the newest verify run with these pins, finished or not complete. After the merge, do not push the `verify-run/` branch again: that starts a new run, and if it is partial the front page undercounts. If it happens, rerun its failed jobs, then run `gh workflow run book.yml`.
- macOS jobs can fail with "not acquired by Runner" when GitHub has no free Macs. Rerun them with `gh run rerun <run> --failed`, and do not publish before they pass, or their recipes show as partial.
- `Surly.*` versions repeat across local builds, so `env.sh` sets a fresh `NUGET_PACKAGES`. Do not verify against the global cache.
- On Windows each `curl` takes 1 to 3 seconds to start, and newly built programs can be held for minutes by a virus scan. A script with many curls needs a `timeout:` above 30 seconds.
- Other work on the machine makes timing-sensitive recipes fail at random. See `Flaky-Recipes.md`.
