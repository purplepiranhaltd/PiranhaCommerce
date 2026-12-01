#!/usr/bin/env bash
# Waits until an app is running the expected build and its key pages work:
#   check-deployment.sh <base-url> <release> <path>...
# Every response carries an X-Release header, "<version>+<release>", read from the running program. An answer from the old build while a new one is
# starting does not count, even when it is a 200. It passes when, in one round, every path answers 200 (redirects are not followed) from the
# expected build. It fails after CHECK_TIMEOUT seconds (default 300).
set -u

if [ "$#" -lt 3 ] || [ -z "$2" ]; then
  echo "usage: $0 <base-url> <release> <path>..." >&2
  exit 2
fi
base=${1%/}
release=$2
shift 2
deadline=$((SECONDS + ${CHECK_TIMEOUT:-300}))

while true; do
  ready=true
  report=""
  for path in "$@"; do
    # A GET, not a HEAD: the pages answer HEAD with 405. A connection failure leaves no status line.
    headers=$(curl --silent --max-time 30 --dump-header - --output /dev/null "$base$path" | tr -d '\r')
    status=$(printf '%s\n' "$headers" | awk '/^HTTP\// { s = $2 } END { print s }')
    running=$(printf '%s\n' "$headers" | awk 'tolower($1) == "x-release:" { r = $2 } END { print r }')
    report+="  ${status:-no answer} $path (running ${running:-unknown})"$'\n'
    if [ "$status" != 200 ] || [[ "$running" != *"+$release" ]]; then ready=false; fi
  done

  echo "$base, waiting for $release:"
  printf '%s' "$report"
  if $ready; then
    echo "$base is running the new build and its pages work."
    exit 0
  fi
  if [ "$SECONDS" -ge "$deadline" ]; then
    echo "::error::$base did not pass in time. The last results are above."
    exit 1
  fi
  sleep "${CHECK_INTERVAL:-10}"
done
