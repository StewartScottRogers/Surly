# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Runs a command and says whether it took 2 seconds or more. Exits with the command's exit code.
# Usage: sh timed.sh <command> [<argument>...]
started=$(date +%s)
"$@"
status=$?
if [ $(($(date +%s) - started)) -ge 2 ]; then echo "2 seconds or more"; else echo "under 2 seconds"; fi
exit "$status"
