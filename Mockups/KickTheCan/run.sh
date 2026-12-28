#!/bin/sh
# All three pictures at once. ./run.sh [scale], OUT=folder
s=${1:-1}; export OUT=${OUT:-.}
python3 clay.py $s >$OUT/a.log 2>&1 & python3 chalk.py $s >$OUT/b.log 2>&1 & (python3 tape.py $s && python3 tape_fx.py) >$OUT/c.log 2>&1 & wait
