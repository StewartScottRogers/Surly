<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# compression-dictionary facts
Checked against: surl 0.4.0-preview.32, curl 0.4.0-preview.31, 2026-12-24, windows.

- surl `--compression-dictionary "/file;match=/pages/*;id=x"` names a served path; curl's option of the same name takes a store folder.
- surl answers `dcz` when dcb and dcz are offered alike, as curl does. To see `dcb` from surl, send `Available-Dictionary` and `Accept-Encoding: dcb` with -H; curl then does not decode the body.
- Never an error for a client: unknown hash, path outside `match` or a changed dictionary gives 200 and the whole body. A missing dictionary file does not stop the start. Unknown key: exit 2.
- Size on the wire: `-w %{size_download}`; in Curl.Api the `Content-Length` header or `Info.ContentLengthDownload` (`SizeDownload` was 0).
- Store `compression_dictionaries`: `list_dictionaries`, `read_uses` (`path`, `dictionary_path`, `coding`, `original_bytes`, `encoded_bytes`).
- Two surl processes cannot share one `--directory`: exit 124.

## Recipes
compression-dictionary-serve-a-dictionary, compression-dictionary-receive-a-dictionary-compressed-response and their twins.
