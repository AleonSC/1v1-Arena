#!/bin/sh
# ./run.sh [size 1] [samples 48] [look-shot ...]    everything, two at a time
cd "$(dirname "$0")"; size=${1:-1}; n=${2:-48}; [ $# -ge 2 ] && shift 2
[ $# -eq 0 ] && set -- apollo-land apollo-dig apollo-lift film-land film-dig film-lift card-land card-dig card-lift bit-land bit-dig bit-lift
mkdir -p work
printf '%s\n' "$@" | xargs -P ${JOBS:-2} -I{} sh -c 'a={}; l=${a%-*}; s=${a#*-}; z='$size'; [ $l = bit ] && z=1; python3 looks.py $l $s $z '$n' > work/$a.log 2>&1 || tail -3 work/$a.log'
node hud.js "$@"
for a in "$@"; do python3 finish.py ${a%-*} ${a#*-}; done
