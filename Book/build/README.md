# Build, verify, lint

## Once, on any machine

```
npm install -g asciidoctor          # the reference renderer (Node)
pip install pyyaml                  # the scripts' one dependency
```

Portable Document Format and EPUB need the Ruby renderers (`gem install asciidoctor-pdf asciidoctor-epub3`); the build adds them once they are decided.

## Every time

```
python3 build/lint.py     # shape: sections, anchors, copyright, options explained, references resolve
python3 build/verify.py   # truth: runs every case against surl and curl, writes verified.yml per recipe
python3 build/build.py    # the book
python3 build/film.py     # the Gource film of Surly, Curl and Surl growing, and its cuts, into images/ (Gource and ffmpeg; xvfb-run without a display); the book workflow renders it on every publish
python3 build/site.py     # the website into out/site/: cover, a searchable folded contents, one page per recipe (claims and references folded), the whole book folded by part, chapter and recipe, all in site/surly.css and surly.js; the path for AI agents (machine.py: llms.txt, a Markdown list per chapter and per protocol, every recipe as Markdown, index.json, sitemap.xml; ADR-0014); the pitch into dist/ (cover PNG and PDF need Node with playwright, skipped without it)
```

`verify.py` finds `surl`, `curl`, `dotnet`, `surl-mcp` and `curl-mcp` on PATH, or takes `SURLY_SURL`, `SURLY_CURL`, `SURLY_DOTNET`, `SURLY_SURL_MCP` and `SURLY_CURL_MCP`; it needs only the ones the selected recipes use, and records only their versions. It accepts recipe keys to run a subset. For a case whose output is checked with `stdout-matches`, it keeps what was printed under `observed` in `verified.yml`, and the book shows that as the result (ADR-0030). A recipe stays `draft` until it has been verified against released binaries and packages; the book says so under each Solution.

`verify_results.py` brings CI's results into a build (ADR-0016): it finds the latest verify run made from the same `pins.yml` and `packages.yml`, downloads its artifacts, merges the three platforms, and writes `verified.yml` (with `--into-tree`) only into recipes whose inputs are unchanged since that run. `book.yml` runs it before `build.py`, so the website shows what was verified and marks the rest as drafts. Without `--into-tree` it reports and writes nothing. A recipe that passed only on a retry, or that a platform has not run, gets the status `partial`, not `verified` (ADR-0030). It needs `gh` with a token that can read Actions. Artifacts are kept 90 days, so a pin set with no verify run for 90 days falls back to drafts: run `gh workflow run verify.yml` to renew them.

`coverage.py` lists the protocols that lack their triplet of recipes (ADR-0023). It asks the pinned programs for every scheme and every feature with no scheme (`surl -V`, `curl --version`, `curl --extended-help`), then checks `editorial/plan.yml` for one triplet id whose console, csharp and mcp rows all name the protocol. Planned rows count. It exits 1 while any protocol is below the minimum; `--all` lists every protocol. Source `.rel/pN/env.sh` first, so that the pinned builds answer.

The website's small index for agents, `index-small.json` (ADR-0032), is written by `agent.py` beside the full `index.json` and `index.jsonl`.

`curl_needed.py` works out each recipe's `curl: any | surly` (ADR-0031), which the website's records carry. What the pinned curl has beyond upstream is kept in `curl-additions.yml`: after re-pinning Surly.Curl, source `.rel/pN/env.sh` and run `python3 build/curl_needed.py`, or `build.py` stops. `--list` prints the recipes marked `any`, for a run with upstream curl.

`build/recipes.py` is the shared definition of a recipe (folders, `recipe.yml`, placeholders, how a case's command is spelled) that all three scripts import.

`setup:` (schema 2) is a list of command lines run in the recipe's working directory after the fixtures are written and before any server starts: certificates with `openssl`, SSH keys with `ssh-keygen`. Each must exit 0 and none is a claim; the book prints them first in the Solution, and `run.sh`/`run.ps1` run them too. Keys and certificates are made this way, never committed as fixtures: they would expire and they would be private keys in a public repository. `Book/.gitignore` keeps the ones a reader's `run.sh` makes out of git.

`seed:` (schema 2) is a list of command lines run after every server is ready and before the first case: it puts mail, files or messages into the running servers, so even the Solution starts from a known store. Like `setup:`, each must exit 0, none is a claim, and the book prints them in the Solution between the server and the solution's own command.

`platforms:` on a case (`[windows]`, `[linux, macos]`) says where its claim holds; elsewhere verify reports the case as skipped, not failed, and the claims table says "(Windows only)". Use it only for behaviour that belongs to the platform (WinLDAP, SSPI logins), with the reason in the claim.

`platforms:` on a server says where it can start; elsewhere verify does not start it, so every case that talks to it needs the same `platforms:`. Use it only for a listener that belongs to the platform (a Hyper-V socket).

`restart:` on a case (schema 2) names one or more servers under `servers:`; verify stops each and starts it again, same command and same ports, before that case runs, so what a server keeps across a restart is a claim with a case. The claims table says "after restarting `main`".

Placeholders: `{{port}}` and `{{port2}}` to `{{port9}}` are each a free port at run time, shown in the book as 8080 to 8088, so one recipe can run several listeners, or two servers side by side (a default one and a loosened one). A server with `ready: port` is waited for on every port its command names; `ready: none` for a UDP listener such as TFTP. `{{null}}` is `/dev/null`, or `NUL` on Windows. `{{dir}}` is the absolute path of the folder the case runs in, in the form a `file://` URL takes after `file://`, so `curl "file://{{dir}}/data/hello.txt"` reads a fixture (ADR-0025): `verify.py` gives the real folder, percent-encoded, with a leading slash before a Windows drive; the book and `run.sh` show `$PWD`; `run.ps1` computes `$surlyDir`. Quote the URL. It is for case and seed commands; `setup:` lines in `run.ps1` run through `cmd`, where `$surlyDir` is not expanded.

## C# programs (schema 2, ADR-0008)

A `program:` case is a C# file-based app beside `recipe.yml`. verify builds it once with `dotnet build <file>.cs`, then runs each case with `dotnet run --no-build <file>.cs -- <args>` in the recipe's temporary directory, so stdout is the program's alone. It needs the .NET 10 SDK or later.

```
python3 build/pin.py Surl.Api 1.0.0     # pin a package for the whole book: packages.yml and every #:package line
python3 build/api_extract.py            # after re-pinning a C# library: its public API into references/api.json, for the site's API reference (ADR-0029); lint fails until it is run
SURLY_NUGET_SOURCE=/path/to/feed python3 build/verify.py <key>   # add a local folder or feed, for packages not yet published
```

`build/packages.yml` is the one place package versions are pinned. Every `#:package` line must name its package at that version (lint checks it), so a reader can copy a program and run it as printed. `#:project` is refused: the book tests what a reader can install. NuGet caches a package by version, so after repacking the same version into a local feed, delete it from `~/.nuget/packages/` before verifying again.

## MCP recipes (schema 2, ADR-0008 as amended)

An `mcp` recipe is written like a `csharp` one: each case is a `program:`, a C# file-based app on the official MCP SDK (`ModelContextProtocol.Core`, pinned in `packages.yml`). The program starts `surl-mcp` and `curl-mcp` by name with `StdioClientTransport`, confines them with the environment variables `SURL_MCP_ROOT` and `CURL_MCP_ROOT` set to its working directory, calls their tools, and prints what the claims check. verify finds the hosts on PATH or through `SURLY_SURL_MCP` and `SURLY_CURL_MCP`, and puts small `surl-mcp` and `curl-mcp` shims first on PATH for these programs only, so a host built under another name (`Curl.Mcp.exe`) is still found by name. It records each host's version from the MCP handshake, and the SDK's version from the program's `#:package` line. lint reads the tools a program calls from its `CallToolAsync("...")` calls and checks each is in `mcp-tools` and explained in the Discussion. The build writes `mcp.json`, a client configuration for the two hosts, beside `run.sh`.

Pass a host's root as an environment variable, never as an argument with a path in it: on Windows the SDK starts a host through `cmd.exe`, which breaks on a path with a space.

```
SURLY_SURL_MCP=/path/to/surl-mcp SURLY_CURL_MCP=/path/to/curl-mcp python3 build/verify.py <key>
```

Not committed: `generated/`, `out/`, and each recipe's `.generated/`. Committed: each recipe's `run.sh`, `run.ps1`, and fixtures. Never `verified.yml`: CI keeps those (ADR-0012, ADR-0016).

## Commit signing (once, the author)

Run these two commands once on the machine you commit from; they create a key tied to your GitHub email and tell git to sign every commit with it.

```
ssh-keygen -t ed25519 -C "Stewart.Rogers@pobox.com" -f ~/.ssh/surly-signing -N ""
git config --global gpg.format ssh && git config --global user.signingkey ~/.ssh/surly-signing.pub && git config --global commit.gpgsign true
```

Then add `~/.ssh/surly-signing.pub` to GitHub as a **signing key** (Settings > SSH and GPG keys > New SSH key > Key type: Signing Key) so GitHub shows commits as Verified. Tick the box in `../RIGHTS.md`.
