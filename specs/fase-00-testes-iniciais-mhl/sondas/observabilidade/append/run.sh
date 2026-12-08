#!/bin/sh
# Runs the appenders at the same time on one file, then the check.
# usage: run.sh <dir> <count> <size> [writers]
set -e
here=$(cd "$(dirname "$0")" && pwd)
dir=$1; count=$2; size=$3; writers=${4:-2}
file="$dir/events-$size.jsonl"
rm -f "$file"
i=0
while [ "$i" -lt "$writers" ]; do
    i=$((i + 1))
    mhl run "$here/appender.mh" --env-file /dev/null --state-dir "$dir/state-$size-$i" \
        --input file="$file" --input writer="w$i" --input count="$count" --input size="$size" >"$dir/appender-$size-$i.log" 2>&1 &
done
wait
mhl run "$here/check.mh" --env-file /dev/null --state-dir "$dir/state-check-$size" --input file="$file" | grep '^check:'
