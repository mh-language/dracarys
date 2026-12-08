#!/bin/sh
# Calls the Whoami skill twice through message/send (blocking) and prints the
# data part of each answer. usage: call.sh <port> <token>
port=$1; token=$2
for label in first second; do
    curl -s -X POST "http://127.0.0.1:$port/" -H "Authorization: Bearer $token" -H 'Content-Type: application/json' \
        -d '{"jsonrpc":"2.0","id":"'$label'","method":"message/send","params":{"configuration":{"blocking":true},"message":{"role":"user","messageId":"m-'$label'","parts":[{"kind":"text","text":"Whoami"}],"metadata":{"skill":"Whoami","input":{"label":"'$label'"}}}}}' \
        | grep -o '"data":{[^}]*}'
done
