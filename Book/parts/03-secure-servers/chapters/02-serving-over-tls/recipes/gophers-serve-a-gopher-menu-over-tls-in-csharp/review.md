<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: gophers-serve-a-gopher-menu-over-tls-in-csharp

Verdict: accept with fixes

Checked against Book/REVIEW.md (items 1 to 12), Book/AI.md, recipe.yml, recipe.adoc, program.cs and verified.yml (verified 2026-12-09, windows, all four cases pass; not re-run).

1. Fixed (item 5, minor): the Discussion said a certificate test "never uses" `VerifyPeer = false` and that it "would pass whether the certificate was good or not". "Never" had no case behind it. Reworded to "should not use it: here it passed with a certificate no authority signed, so it would not tell a good certificate from a bad one", which restates the `skip-verification` case. No case changed.
2. Note for the author (items 4 and 12, not changed): the `solution` claim says the menu arrives "as one type 0 line", but `program.cs` prints only the first line of the menu. The test proves the first line, not that there is only one. Consider "the first menu line is a type 0 line for hello.txt".
3. Note (item 12, not changed): `program.cs` returns 60 for any `CurlException`, while printing the real code. The cases only exercise code 60, so a port can implement from them, but the prose "the program prints the code and returns `60`" is true of the program, not of curl's exit codes in general.
4. Note (item 7, not changed): the wrong-name refusal says why (the certificate holds only `127.0.0.1`) but names no loosening option other than `VerifyPeer = false`. No case exists for a narrower option, so none was added.

Fitness, truth and reader checks otherwise pass: the Problem is in the reader's words, the Solution is the simplest one (one trust option), every option used is explained as used here, TLS is spelled out on first use, no exclamation marks, "simply" or "just", and the See Also targets exist.
