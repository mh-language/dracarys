#!/bin/sh
# Runs a writer and a reader at the same time on one status file.
# usage: run.sh <dir> <mode> <count> <size> <reads> [rounds]
set -e
here=$(cd "$(dirname "$0")" && pwd)
dir=$1; mode=$2; count=$3; size=$4; reads=$5; rounds=${6:-1}
file="$dir/status-$mode.json"
rm -f "$file" "$file.tmp"
mhl run "$here/writer.mh" --env-file /dev/null --state-dir "$dir/state-w-$mode" \
    --input file="$file" --input mode="$mode" --input count=1 --input size="$size" >/dev/null
mhl run "$here/writer.mh" --env-file /dev/null --state-dir "$dir/state-w-$mode" \
    --input file="$file" --input mode="$mode" --input count="$count" --input size="$size" | grep '^writer' &
mhl run "$here/reader.mh" --env-file /dev/null --state-dir "$dir/state-r-$mode" \
    --input file="$file" --input reads="$reads" --input rounds="$rounds" | grep '^reader' &
wait
