<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# Review: surl-recover-when-a-port-is-taken-in-csharp
Verdict: accept with fixes

Checked against the pins in `.rel/p23` on 2026-12-03, windows: dotnet 11.0.100, Surly.Surl.Api 0.1.16, Surly.Curl.Api 0.4.0-preview.8, and surl 0.1.16 for side checks. `verify.py` reports `verified`, 3 of 3 cases pass. No case added or changed; `recipe.yml` and `fixture.cs` are untouched.

## Findings
1. Fixed: the Discussion said the `when` filter "catches only a taken port". `BindFailed` is wider: `surl http://203.0.113.1:0` also exits `45`, with `Address not available`. The sentence now says the filter catches `BindFailed`, and that it means the taken port here because the address is fixed at `127.0.0.1`. A reader who changes the address would see the retry on port 0 fail too. The recipe has no case for that, and the Discussion makes no claim about it.
2. Fixed: "Any other refusal is a mistake port 0 would not fix" claimed more than the `other-refusals` case, which tries one other refusal. It is now stated as how the program treats them.
3. Fixed: the closing paragraph offered the fallback to a test whose application is configured with the fixed port, without saying that the application must then be given the new address. Added "provided the test can then hand `BoundUrl` to whatever has to connect".
4. Fixed: "Uniform Resource Locator (URL)" and "Transmission Control Protocol (TCP)" are now spelled out at first use in the Discussion.
5. Fixed: the `127.0.0.1:8080` message is now introduced with "such as", because the port in a run is not 8080.
6. Not verified here: Linux and macOS. `verified.yml` lists windows only, so the `Address already in use` match on the other two platforms rests on their own runs.
