#!/bin/sh
# ./run.sh [size .7] [samples 16] [shot ...]    pictures/<shot>.jpg, three at a time
cd "$(dirname "$0")"; size=${1:-.7}; n=${2:-16}; [ $# -ge 2 ] && shift 2 || shift $#
[ $# -eq 0 ] && set -- tap watch mash thrown fury tally calls
mkdir -p work
printf '%s\n' "$@" | grep -v calls | xargs -P 3 -I{} sh -c "python3 scene.py {} $size $n > work/{}.log 2>&1 || tail -3 work/{}.log" &
node hud.js "$@"; wait
printf '%s\n' "$@" | xargs -P 3 -n 1 python3 finish.py
