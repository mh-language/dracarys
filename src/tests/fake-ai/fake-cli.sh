#!/bin/sh
# The fake AI CLI of the E2E (F08-T09). GENDRY_AI_TEST_COMMAND of
# src/tests/e2e/compose.test.yml runs it in place of an AI CLI, in the issue's
# working copy (its cwd), with the prompt on stdin:
#
#     sh fake-cli.sh <mode> <cwd-log> <state-dir> [<snapshot-url> <snapshot-log>]
#
# - Appends the working directory (pwd -P) to <cwd-log>, a file outside the
#   copy, so the E2E sees which directory the CLI received (CO-07).
# - With <snapshot-url>, appends what it answers (the FakeGitHub's
#   /_control/state) as one line to <snapshot-log>, before the edit, so the E2E
#   sees the labels of the issue at the moment of the first edit (CO-01).
# - Runs fake-cli.mh, beside this file, with the mode (cli-success or
#   cli-failure) and its state in <state-dir>, also outside the copy.
# - Prints what fake-cli.mh says without the lines of mhl itself (session,
#   step, executed), so the first line is the summary, as an AI CLI prints it.
#   Its stderr passes through, and it exits with the code of mhl run.
set -u

mode="${1:-cli-success}"
cwd_log="${2:-/tmp/fake-ai-cli.cwd}"
state="${3:-/tmp/fake-cli}"
snapshot_url="${4:-}"
snapshot_log="${5:-/tmp/fake-ai-cli.github}"
here=$(cd "$(dirname "$0")" && pwd -P)

pwd -P >> "$cwd_log"

if [ -n "$snapshot_url" ]; then
    curl -fsS --max-time 10 "$snapshot_url" >> "$snapshot_log" || printf '{}' >> "$snapshot_log"
    printf '\n' >> "$snapshot_log"
fi

out=$(mhl run "$here/fake-cli.mh" --env-file /dev/null --state-dir "$state" --input "mode=$mode")
status=$?

printf '%s\n' "$out" | grep -v -e '^session: ' -e '^step: ' -e '^executed ' || true

exit "$status"
