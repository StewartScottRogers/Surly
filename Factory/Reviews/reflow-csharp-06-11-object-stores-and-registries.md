<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Reflow review: reflow-csharp-06-11-object-stores-and-registries

Verdict: accept with fixes

Scope: the 13 programs below. Each was read against the human-readable-csharp skill, against its old version (`git diff`), against the stdout and exit expectations of every case in its recipe.yml, and against recipe.adoc. Every recipe has a `verified.yml` dated 2026-12-07. Only the `*.cs` files show as changed in these folders, apart from that `verified.yml`. No `#:package` line, Surl or Curl API name, MCP tool name, argument key or MSTest usage changed. The only `using` lines added are `System.Security.Cryptography` in the two s3-resume programs, which replaces the fully qualified `RandomNumberGenerator`. Every name that recipe.adoc puts in backticks is an API, protocol or tool name, and each one is still in the program. No local name that recipe.adoc relies on was renamed.

1. oci-push-and-pull-through-a-test-registry-in-csharp, `build-and-deploy.cs`. **Fixed.** The boolean `hashesToItsName` was not phrased as a question, which skill rule 1 requires. It is renamed `hasTheRightHash`, a rename of a local only. Otherwise accept: `Deploy` and the new `CheckEveryBlobTheManifestNames` still stop at the first bad blob and print the same lines. `Request`, `Pull`, `Build` and the exit codes 0 and 1 are unchanged, and the `BuildManifest` JSON is the same bytes, so the digest `sha256:267a1a95…` holds.

2. s3-resume-a-ranged-download-from-an-agent and s3-resume-a-ranged-download-in-csharp, `program.cs`. **Fixed.** `matchesTheObject` is renamed `isTheObjectsFirstHalf`, for the same reason as finding 1. Otherwise accept. The agent version moves each try into `FetchOnce`: it still uses the same curl arguments, a 4xx or 5xx report still returns false before a cut is counted, and the `.try` file is still appended and deleted. In the C# version, `FetchOnce` returns null where the old loop returned false on a status other than 206. A cut still counts `cutConnections` and keeps the bytes received, and the `while` read loop adds the same byte count as the old `for` loop. The `refused` case still prints no match line.

3. s3-sync-a-folder-to-a-bucket-from-an-agent and s3-sync-a-folder-to-a-bucket-in-csharp, `program.cs`. **Fixed.** `matchesTheFolder` is renamed `isTheSameAsTheFolder`, for the same reason as finding 1. Otherwise accept. The tuple `(Size, ETag)` became `record ListedObject`, with the same regex and dictionary. `ChangeOneFile` and `FilesToSync` replace repeated literals with the same text and order. `ResyncAfterOneFileChanges` swaps the old ternary for a guard clause and prints the same line. `CountStoredPuts` counts the same events, and `DescribeRefusal` prints the same groups.

4. az-test-an-azure-upload-locally-from-an-agent and az-test-an-azure-upload-locally-in-csharp, `program.cs`. Accept. In both, the switch now calls one method per scenario, and each method prints the old line word for word (`the upload's own hash` and `the file's own hash` are kept apart). The C# version's `Send` lost an unused `withToken` parameter, which every caller had left true. The header rules are unchanged, and so is the default that reads the file back only for `put`. The new `AzureBlobCaller` class is declared after the top-level statements, as C# requires.

5. gs-read-a-gcs-object-as-a-file-from-an-agent and gs-read-a-gcs-object-as-a-file-in-csharp, `program.cs`. Accept. The result tuples became `record CurlCall` and `record ObjectAnswer`, and `Line`/`Show` became `Describe` with the same format. The agent version's `Curl` still reads only the stream that the exit code selects, then trims it and drops CR. `wrongSecret` is a named copy of the literal it replaced. `HmacKey`, `OAuthToken` and `BasicLogin` build the same options as `Hmac`, `Token` and `Basic` did.

6. oci-check-a-pushed-image-manifest (`check-manifest.cs`), oci-check-an-image-landed (`check-image.cs`), oci-push-and-pull-through-a-test-registry-from-an-agent (`push-and-pull.cs`). Accept.
   - The order of pushes and the `digest-checked` mismatch are unchanged, and so are the lost and corrupt edits to the store and the order of the checks (missing, then size, then hash).
   - `ShortDigest`, `HexHash` and `BlobPath` give names to the old `[..19]` and `[7..]` slices.
   - `FindTheTaggedManifest` returns null only where the old catch printed the none lines, and the same lines follow.
   - The plural line in `Audit` matches the old ternary.
   - `Build41LayerDigest`, `Build42LayerDigest` and `EmptyConfigDigest` hold the same hex as the literals they replace.
   - `SurlFolderPage` is a real Surl.Api type, already used in Part 2.

7. s3-test-an-aws-sdk-client-locally, `program.cs`. Accept. The put happens first and the scenario switch follows, all inside the same try. The `get` case still lets the second `GetObjectAsync` throw into the catch, which prints the exception and the store. `checksum` prints the same filtered and sorted header lines.

Nits, left as they are: `var boundUrl = new Uri(...)` meets rule 2 (the type is on the right). The agent programs' `StartHost` is the same six lines in each file, and that is fine for programs that each stand alone.
