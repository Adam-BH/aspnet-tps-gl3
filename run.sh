#!/usr/bin/env bash
# Lance un TP : ./run.sh TP1 | TP2 | TP3 | TP4
set -euo pipefail
cd "$(dirname "$0")"
case "${1:-}" in
  TP1) ;;
  TP2|TP3) source ./env.sh; use_tp "Tp${1#TP}" ;;
  TP4) source ./env.sh ;;
  *) echo "Usage : ./run.sh TP1|TP2|TP3|TP4"; exit 1 ;;
esac
cd "$1"-*/
exec dotnet run
