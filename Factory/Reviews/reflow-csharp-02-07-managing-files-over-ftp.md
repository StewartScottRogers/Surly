<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-02-07-managing-files-over-ftp

Verdict: accept

Scope: the ten programs of chapter 07 (`git diff` against `beb84fc7`), read line by line against the human-readable-csharp skill and against the old code for behaviour. No fixes were made; the notes below are minor and do not justify a re-verify.

What was checked, for all ten recipes:

- Behaviour and output. Every printed line keeps its text and order. The scenario switches, seeded files, surl options, curl argument lists, polling deadlines, and the commands and replies the programs filter are all unchanged. Some rewrites are equivalent but not identical, so I checked each: in `ftp-resume-an-interrupted-upload-in-csharp`, `Append = offset > 0` matches the old `mode != "restart" && offset > 0`, because restart gives offset 0. The early `return 0` when nothing is left still holds without the empty `rest` array. In `ftp-rename-and-delete-a-file-from-an-agent`, `ExitCodeOf` uses `GetInt32()` where the old code printed the raw `JsonElement`, and both print the same integer. In `ftp-resume-an-interrupted-upload-from-an-agent`, `Random(2026)` is still drawn once, before the server starts. Every `verified.yml` is newer than its `.cs` and passes every case (Windows), so the recipes' own expectations confirm this.
- `#:package` lines, Surl and Curl API names, and MCP tool names and arguments are untouched. No test code is involved.
- recipe.adoc: none of the ten names a helper the programs renamed. The one place that did is `ftp-resume-an-interrupted-upload-in-csharp/recipe.adoc`, which the author updated to `RemoteSizeAsync` and `ResumeUploadAsync`, matching the program.

Findings:

1. ftp-make-and-remove-folders-in-csharp/folders.cs (`FolderRepliesIn`) and ftp-make-and-remove-folders-from-an-agent/folders.cs (`FolderRepliesInAsync`): the guard is `bool isExchangeRecordedYet = ...; if (!isExchangeRecordedYet)`, a negated boolean. The skill prefers a positive condition, for example `if (server.Exchanges.Count <= exchangeIndex)`. This is a nit and was left as is.
2. ftp-resume-an-interrupted-upload-in-csharp/resume-upload.cs (`DescribeResultAsync`): `isSameAsLocal` is computed for every mode, but only the default branch uses it. It has no effect on output. A nit, left as is.
3. ftp-make-and-remove-folders-in-csharp and -from-an-agent (`AddUnlessEmpty`): a four-line helper for one `if`. It reads fine and keeps `DescribeStoreAsync` at two levels of nesting, which the skill asks for. No change.
4. All five -from-an-agent programs: the `StartHostAsync`, `StartFtpServerAsync` and `SurlOptionsFor` extraction is consistent across the chapter, and the scenario bodies now read as named steps. Good work, and nothing to change.
5. All five -in-csharp programs: the renames (`which` to `scenario`, `Send` to `UploadLineAsync`/`ListFolderAsync`, `Recorded` to `Recorded…Commands`) and the explicit types follow the skill. Each poll loop keeps its "the record can trail" comment, which explains why the loop exists. No change.
