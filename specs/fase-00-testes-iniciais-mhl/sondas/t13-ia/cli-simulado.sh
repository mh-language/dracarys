#!/bin/sh
# F00-T13: CLI de IA simulado. Grava um arquivo no diretório atual e responde.
# Argumentos: -p <prompt> [demais flags ignoradas]. SONDA_IA_DORMIR atrasa a resposta.
sleep "${SONDA_IA_DORMIR:-0}"
printf 'editado por cli simulado\n' > editado.txt
printf 'cwd=%s prompt=%s herdada=[%s] argv=%s\n' "$(pwd -P)" "$2" "$SONDA_HERDADA" "$*"
