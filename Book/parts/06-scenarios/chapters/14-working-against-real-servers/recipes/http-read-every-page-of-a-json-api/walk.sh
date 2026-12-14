# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Reads every page of a JSON list whose Link header names the next page. It prints the whole
# list, and only when every page arrived; otherwise it prints nothing and exits:
#   1        a page answered with a status other than 200, or is not a JSON array
#   3        the next page is on another scheme, host or port
#   4        there are more than 100 pages
#   others   curl's own exit code, such as 22 for an error status
# Usage: sh walk.sh <first-page-url> [curl options, such as -u or -H]
url=$1
shift
origin=$(printf '%s\n' "$url" | sed 's|^\([a-z]*://[^/]*\).*|\1|')
pages=walk.$$
mkdir "$pages" || exit
trap 'rm -rf "$pages"' EXIT
files=
count=0
while [ -n "$url" ]; do
    count=$((count + 1))
    if [ "$count" -gt 100 ]; then
        echo "walk: more than 100 pages" >&2
        exit 4
    fi
    answer=$(curl -g -sS -f -o "$pages/$count.json" -w '%{http_code} %header{link:all:, }' "$@" "$url") || exit
    status=${answer%% *}
    if [ "$status" != 200 ]; then
        echo "walk: page $count answered $status" >&2
        exit 1
    fi
    files="$files $pages/$count.json"
    url=$(printf '%s\n' "${answer#* }" | tr '<' '\n' | sed -n 's/^\([^>]*\)>.*rel="next".*/\1/p')
    case $url in
        "") ;;
        "$origin"/*) ;;
        //*) echo "walk: not following $url" >&2; exit 3 ;;
        /*) url=$origin$url ;;
        *) echo "walk: not following $url" >&2; exit 3 ;;
    esac
done
python3 -c 'import json, sys
pages = [json.load(open(name, "rb")) for name in sys.argv[1:]]
if not all(isinstance(page, list) for page in pages):
    sys.exit("walk: a page is not a JSON array")
print(json.dumps([item for page in pages for item in page]))' $files
