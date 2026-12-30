# Curl bug report, 2026-12-29: a small form's body is sent apart from its head

Build: Curl v0.4.0-preview.34, win-x64. Seen first on macOS in Libcurl (verify run 52519456841, recipe `http-post-a-form-with-curl-mime`: 0 bytes sent, expected 325; passed on the second try).

1. Run a server that reads up to the end of the request head and answers `405` with `Connection: close` at once.
2. `curl -sS -o NUL -w "%{http_code} %{size_upload}" -F title=November -F "file=@nov.csv;type=text/csv" http://127.0.0.1:<port>/reports`, with a file of 22 bytes, 12 times.

| Client | Body bytes in the server's first read | Printed |
|---|---|---|
| curl 8.23.0 (Windows) | 325, 12 of 12 | `405 325`, 12 of 12 |
| curl 8.22.0 (MSYS2) | 325, 12 of 12 | `405 325`, 12 of 12 |
| Curl v0.4.0-preview.34 | 0 in 10, 325 in 2 | `405 0` in 10, `405 325` in 2 |

Expected: the head and a body that fits go out in one write, as from the original. When a server answers early, Curl otherwise stops before the body, and `%{size_upload}` and `CURLINFO_SIZE_UPLOAD_T` depend on timing.

The original curl 8.24.0 itself was not at hand; the two above are older. Other bodies than `-F` were not tried.

**Fixed** in Curl v1.0.0 (BL-7602), checked 2026-12-29: `http-post-a-form-with-curl-mime` passed at the first try on Linux, Windows and macOS (run 52637525554).
