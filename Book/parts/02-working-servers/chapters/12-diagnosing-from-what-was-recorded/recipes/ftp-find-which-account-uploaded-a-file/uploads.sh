#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# uploads.sh PORT: the uploads to be traced. alice stores export.csv, bob replaces it, and alice then tries
# one past the size limit. Exit 0 when the first two are stored and the third is refused (curl exit 70).
url="ftp://127.0.0.1:$1/export.csv"
curl -sS -u alice:north-7 -T good.csv "$url" || exit 1
curl -sS -u bob:south-9 -T bad.csv "$url" || exit 1
curl -sS -u alice:north-7 -T big.csv "$url"
test $? -eq 70
