<!-- Copyright (c) 2026 Stewart Rogers. Prose CC BY-ND 4.0. -->
# resumable-upload facts
Checked against: surl 0.4.0-preview.32 (Surl 0e5e7df753), curl 0.4.0-preview.31 (Curl 1aacee858f), 2026-12-24, Windows.

- `surl --resumable-uploads` needs `--allow-uploads` (exit 2 without). Its `OPTIONS` offers tus and states an `Upload-Limit`, so `curl --resumable-upload` always takes tus; the draft must be sent by hand.
- Break an append: `--fault "drop;after-received-bytes=40;command=PATCH;times=1"`. Without `--resumable-uploads` use `command=PUT`.
- `-v` logs each step: `upload <id> created`, `the request body was cut after 40 bytes`, `is at 40 of 110`, `is at 110 of 110`.
- Unfinished uploads live in memory under `/.surl-uploads/<id>`; the file's own name is 404 until the last byte. Finished by tus: 204. By the draft: 201. Wrong offset by the draft: 409 with the right `Upload-Offset`.
- Expired (`--resumable-upload-lifetime`, seconds): 404. `curl` exits 22, `The upload is incomplete: the server answered HEAD with 404`, and does not start again. To show it: `--fault "delay;stage=command;command=HEAD;ms=20000;times=1"` with a lifetime of 12 (`stage=command` is required), or a moved `TimeProvider`.
- Refused login: `curl` prints the 401 and exits 0 unless `-f` is given.
- The `uploads` store (`seed_upload`, `list_uploads`) is held with `--resumable-uploads` since surl 0.4.0-preview.33: `--seed 'uploads:seed_upload;path=/resumed.bin;length=11;bytes=hello'` starts with an upload half done (Surl's message of 2026-12-24; no recipe shows it).

## Recipes
resumable-upload-take-uploads-that-resume, resumable-upload-resume-a-broken-upload, and their `-in-csharp` and `-from-an-agent` twins.
