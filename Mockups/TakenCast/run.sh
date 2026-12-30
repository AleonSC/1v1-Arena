#!/bin/bash
# All the pictures, four at a time, in about a minute. TAKEN_WORK=folder for what's in between.
cd "$(dirname "$0")"; export TAKEN_WORK=${TAKEN_WORK:-$PWD/work}; mkdir -p "$TAKEN_WORK" pictures; W=$TAKEN_WORK
(cd ../../Art/Taken && python3 stand.py cow > /dev/null) || exit 1   # once: the light, the game's models, and its rules built
export BUILT=1 HUD=0
one() {  # each in a folder of its own: they'd write over each other's shaders
    if [ $# = 1 ]; then
        d=$W/look-${1/\//-}; mkdir -p "$d"; cp "$W/stand.txt" "$W/stand.mesh" "$d"; TAKEN_WORK=$d python3 look.py $1 | tail -1 && cp "$d"/*-front.png "$d"/*-face.png "$d"/*-back.png "$W"
    else
        d=$W/${1#*/}-${2#*/}; mkdir -p "$d/models"; cp -up "$W"/models/* "$d/models"; python3 game.py $1 $2 leap2+0.18=farmer leap2+0.18=alien > "$d/log" 2>&1 || tail -5 "$d/log"
    fi
}
export -f one; export W
printf '%s\n' farmer/{today,sharper,bedtime,boss} alien/{today,sharper,brain,bug} 'farmer/today alien/today' 'farmer/sharper alien/sharper' 'farmer/bedtime alien/brain' 'farmer/boss alien/bug' | xargs -P4 -I{} bash -c 'one {}'
python3 pictures.py
