#!/bin/sh
# Everything light.py does for one map, one step after the other: sh bake.sh Garden (nothing: the house)
export BUZZ_MAP=$1; cd "$(dirname "$0")"; P=${2:-0 1}
[ -n "$SKIP_BUILD" ] || python3 light.py build || exit 1
for i in $P; do python3 light.py page $i || exit 1; done
python3 light.py air && python3 light.py shine && python3 light.py pack
