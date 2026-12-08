#!/bin/sh
# Calls the Echo skill once through message/send (blocking) and prints the task
# state. usage: call.sh <port> <token> <label>
port=$1; token=$2; label=$3
curl -s -X POST "http://127.0.0.1:$port/" -H "Authorization: Bearer $token" -H 'Content-Type: application/json' \
    -d '{"jsonrpc":"2.0","id":"1","method":"message/send","params":{"configuration":{"blocking":true},"message":{"role":"user","messageId":"m-'$label'","parts":[{"kind":"text","text":"Echo"}],"metadata":{"skill":"Echo","input":{"label":"'$label'"}}}}}' \
    | grep -o '"state":"[a-z-]*"' | head -1
