<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-02-04-configuring-a-real-server

Verdict: accept

All eight recipes ran green against the pinned builds (`.rel/p28`: Surl v0.1.16, Curl v0.4.0-preview.13) with `build/verify.py --no-write`, every case. No `#:package`, `using` or test line changed, and no Surl or Curl API name changed. The reviewer made no fixes.

1. ftp-give-a-group-write-access-from-an-agent, `who-may-write.cs`: accepted. `BuildServerArguments` adds `--allow-uploads` and `--allow-plaintext-auth` unless a scenario turns them off. The original added both and then removed one. The argument order is the same, so the command line is the same. `TryAsync` uses guard clauses in place of the nested ternary, and gives the same strings for `codes`, plain refusals and HTTP non-2xx. `StartHostAsync` takes the place of two copies of the transport setup.
2. ftp-give-a-group-write-access-in-csharp, `share-rights.cs`: accepted. `StartServerOrReportAsync` prints the same `refused:` line, and the program still exits 2. The default case is now `TestEditorsWriteAndReadersOnlyReadAsync`. It prints the same lines in the same order, and returns 0 for PASS and 1 for FAIL. `SendAsync` keeps the `password ?? userName + "pass"` rule. The PUT/GET choice is now the named `isUpload`.
3. ftp-offer-a-share-to-ftp-only-from-an-agent, `ftp-only-share.cs`: accepted. `SurveySchemesAsync` prints the same `reached, …` or `exit N` line and the same `not reached:` list as the original. `ListRootNamesAsync` and `ReadHttpStatusAsync` are both pure extractions. Renaming `which` to `mode` touches nothing in `recipe.adoc`.
4. ftp-offer-a-share-to-ftp-only-in-csharp, `ftp-only-share.cs` and `recipe.adoc`: accepted. The program no longer wraps everything in one `try`; a startup refusal is now caught only around `SurlServer.StartAsync`. Nothing else can throw `SurlServerStartException`, so the output is the same. `int statusCode = response.StatusCode` drops a cast that did nothing, because `StatusCode` is an `int`. The Discussion now quotes `"drop=" + dropFolder + ";protocols=ftp"`, which matches the code.
5. http-serve-two-folders-as-shares-from-an-agent and -in-csharp, `two-shares.cs`, and the in-csharp `recipe.adoc`: accepted.
   - The in-csharp `StartServerOrReportAsync` prints `second refused:` even when it starts the first server. The original did the same through one shared `catch`, and the expected output depends on that prefix, so the reviewer left it alone. A later pass could give the first server its own wording, but only if `recipe.yml` changes with it.
   - In `second-writable`, the original stopped the second server and then printed `second: started`. The new code prints the line and then stops the server. The output is the same.
   - The Discussion now names `docsFolder`, which matches the code.
6. surl-split-options-across-config-files-from-an-agent, `split.cs`: accepted. `LayerArguments` drops the original's dead `scenario == "override-before-loses" ? [] : last` branch, because the switch arm above it already caught that scenario. `FindRefusedOptionLine`, `UploadOverHttpAsync`, `UploadOverFtpAsync` and `ReadFromStoreAsync` all keep the original curl arguments and output.
7. surl-split-options-across-config-files-in-csharp, `split.cs`: accepted.
   - `BuildServerOptions` uses two switch expressions in place of the chain of `if`s and the `Add` helper. It yields the same `ConfigFiles` and `AdditionalArguments` for every scenario, and `MaxFileSize = 5` still applies only to `property-before-loses`.
   - `PutOverFtpAsync` reads the store after the `try`, not inside it. Reading the store does not throw `CurlException`, so the output is the same.
   - Nit, not fixed: the server has two names, `startedServer` (nullable) and `server`. This keeps `server` non-null for the local functions that capture it, which is a fair reason. The other recipes use a single `SurlServer?`.
