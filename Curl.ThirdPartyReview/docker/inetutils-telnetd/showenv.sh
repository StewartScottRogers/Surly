#!/bin/sh
# Run by telnetd instead of login. telnetd sets TERM from TTYPE, DISPLAY from XDISPLOC, and passes the
# NEW-ENVIRON USER as $1 (%U); other NEW-ENVIRON variables land in the environment.
echo "TERM=${TERM:-<unset>}"
echo "DISPLAY=${DISPLAY:-<unset>}"
echo "USER(arg)=${1:-<unset>}"
env | grep -v -E '^(PATH|PWD|SHLVL|HOME|_|TERM|DISPLAY)=' | sed 's/^/env: /'
echo "cat hello:"; cat /home/test/hello.txt
while IFS= read -r line; do
  [ "$line" = "exit" ] && break
  echo "echo: $line"
done
