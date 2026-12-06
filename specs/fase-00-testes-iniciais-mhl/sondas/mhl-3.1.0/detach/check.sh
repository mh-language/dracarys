#!/bin/sh
# Usage: check.sh <out>. Waits for the worker and prints what it recorded.
out="$1"
for i in 1 2 3 4 5 6 7 8 9 10; do [ -f "$out/worker-done.txt" ] && break; sleep 1; done
echo "launched: $(cat "$out/launched.txt" 2>/dev/null)"
echo "worker done: $(cat "$out/worker-done.txt" 2>/dev/null || echo MISSING)"
echo "secret in worker env: $(grep -c PROBE_SECRET "$out/worker-env.txt" 2>/dev/null)"
echo "worker parent: $(cat "$out/worker-ps.txt" 2>/dev/null)"
