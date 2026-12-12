# Curl bug report, 2026-12-05 14:00

From the Surly book's re-pin to Curl **v0.4.0-preview.10** (tag commit `5742d1e64c`), against Surl v0.1.16 (`d865bc0e1`). The book's CI ran all 1,000 recipes on Windows, Linux and macOS (run 47565581588). Each item below was re-run locally on Windows (win-x64, the release binaries and nuget.org packages, `.rel/p25`) before this report was written. All three passed on v0.4.0-preview.8 (`e3ec942795`).

| # | What | Platforms | Severity | Kind |
|---|---|---|---|---|
| 1 | `curl -V` no longer lists `smb smbs` under Protocols | all | Medium: scripts that check `-V` before using SMB stop | Regression |
| 2 | Libcurl: the transfer-info callback gets `dltotal` 0 for an FTP download whose size was known before | all | Medium: progress and give-up logic lose the total | Regression |
| 3 | LDAPS on Windows: `--cacert` (or `CertificateAuthorityBlob`) now ends with exit 38 `Server Down` instead of 60 | Windows | Question: is 38 what curl 8.23.0 with WinLDAP does? | Behaviour change |

The book has already taken two other preview.10 changes: the `User-Agent` now says `curl/8.23.0`, and an SMTP sender cut after the message now reports `354` as its last reply (BL-6403). Neither needs anything from Curl.

## 1. `curl -V` leaves SMB out of Protocols

SMB itself still works: every other case of the book's `smb-read-a-share` recipe passes (reading, missing file, wrong password, NTLMv1 refusal and so on). Only the Protocols line is missing it. Curl's own docs in this release add an SMB conformance matrix (BL-6410), so SMB is meant to be in.

Repro:

```
curl -V
```

Observed (Windows; Linux and macOS are the same apart from the first line):

```
curl 8.23.0 (Windows) libcurl/8.23.0 Schannel zlib/1.3.2 WinIDN WinLDAP
Release-Date: 2026-10-14
Protocols: dict file ftp ftps gopher gophers http https imap imaps ipfs ipns ldap ldaps mqtt mqtts pop3 pop3s rtsp scp sftp smtp smtps telnet tftp ws wss
```

Expected: `... scp sftp smb smbs smtp smtps ...`, as in v0.4.0-preview.8 and as curl 8.23.0 built with SMB prints it. `curl_version_info()` (`protocols`) is worth checking too.

Book recipe: `smb-read-a-share`, case `curl-has-smb`.

## 2. Libcurl: `dltotal` is 0 during an FTP download of a known size

The recipe serves a 1,000,000-byte file over FTP and holds the reply to `RETR` for 3 s (and a second file for 600 s). A Libcurl program sets `CURLOPT_XFERINFOFUNCTION` and gives up after 2 s, printing `dlnow` of `dltotal`. On preview.8 the callback saw `dltotal` = 1000000 during the hold, the size curl learns before `RETR`. On preview.10 it sees 0.

Repro (from `Z:\repos\Surly\Book`, with `.rel/p25/env.sh` sourced):

```
python3 build/verify.py --no-write ftp-abort-from-a-progress-callback
```

The server is:

```
surl --allow-anonymous --directory site --fault "delay;stage=command;command=RETR;path=/slow.bin;ms=3000" ftp://127.0.0.1:<port>/
```

and the program is `fetch.cs` in that recipe (Surly.Libcurl 0.4.0-preview.10).

Observed: `giving up after 2 s with 0 of 0 bytes`
Expected: `giving up after 2 s with 0 of 1000000 bytes`, as on preview.8.

Book recipe: `ftp-abort-from-a-progress-callback`, cases `solution` and `called-during-the-hold`.

## 3. LDAPS on Windows: a supplied CA now gives exit 38 `Server Down`, not 60

Is this deliberate? On Windows, curl's WinLDAP backend checks the server against the Windows certificate store and ignores `--cacert`. On preview.8 a search with `--cacert server.pem` failed exactly like one without it, with exit 60. On preview.10, without a CA it still fails with 60, but with the CA it fails with 38 and `Server Down`. The two now differ, which suggests the CA is used somewhere along the way, perhaps since the Windows client-certificate changes (BL-6422/6423/6428). If curl 8.23.0 with WinLDAP does this too, please say so, and the book will follow.

Repro (Windows; server from the book's `ldaps-search-over-tls` recipe):

```
surl --directory site --cert server.pem --key server.key --user alice:s3cret ldaps://127.0.0.1:<port>/ ldap://127.0.0.1:<port2>/
curl -s -S --cacert server.pem -u alice:s3cret "ldaps://127.0.0.1:<port>/dc=example,dc=com?mail?sub?(cn=bob)"
```

Observed: exit 38.
Expected (preview.8, and the book's reading of curl on WinLDAP): exit 60, the same as without `--cacert`.

The same happens through Curl.Api (`ldaps-search-over-tls-in-csharp`, case `ca-blob-ignored`):

```
ldaps, certificate checked: CurlException 60 PeerFailedVerification: schannel: SEC_E_UNTRUSTED_ROOT (0x80090325) - The certificate chain was issued by an authority that is not trusted.
ldaps, certificate trusted: CurlException 38 LdapCannotBind: LDAP local: bind via ldap_win_bind Server Down
```

Expected for the second line: `CurlException 60 PeerFailedVerification`, as for the first.

Repro for both recipes (from `Z:\repos\Surly\Book`, `.rel/p25/env.sh` sourced):

```
python3 build/verify.py --no-write ldaps-search-over-tls ldaps-search-over-tls-in-csharp
```

## Resolved

Checked 2026-12-12 against Curl's history; all three are settled in released Curl, and the book verifies on v0.4.0-preview.22 (CI run 48991713537). Item 1 is deliberate, not a regression: curl 8.23.0 dropped SMB from `-V`, and Curl follows it (BL-6429, Curl ADR-1528). Item 2 is fixed: the SIZE count is published as the download total before RETR (BL-6430, in v0.4.0-preview.11). Item 3 is answered: curl 8.23.0 with WinLDAP also exits 38 with `--cacert`, so Curl matches it (BL-6431).
