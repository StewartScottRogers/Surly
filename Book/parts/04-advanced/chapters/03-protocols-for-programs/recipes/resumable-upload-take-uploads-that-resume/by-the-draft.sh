#!/bin/sh
# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Sends "hello world" to <base>/draft.txt in two parts, by the IETF draft, and prints what
# the server answers. Usage: sh by-the-draft.sh <base URL without a slash at the end>
base=$1
version="Upload-Draft-Interop-Version: 6"

upload=$(curl -s -o /dev/null -w "%header{location}" -X PUT -H "$version" \
  -H "Upload-Complete: ?0" --data-binary "hello " "$base/draft.txt")
echo "before the end, draft.txt: $(curl -s -o /dev/null -w "%{http_code}" "$base/draft.txt")"
echo "kept: $(curl -s -o /dev/null -w "%header{upload-offset}" --head -H "$version" "$base$upload")"

append() {
  curl -s -o /dev/null -w "%{http_code}, offset %header{upload-offset}" -X PATCH -H "$version" \
    -H "Upload-Complete: ?1" -H "Content-Type: application/partial-upload" \
    -H "Upload-Offset: $1" --data-binary "world" "$base$upload"
}
echo "append from 3: $(append 3)"
echo "append from 6: $(append 6)"
curl -s -w "\n" "$base/draft.txt"
