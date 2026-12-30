#!/bin/sh
# Everything the page needs: about ten minutes on 4 cores and 9 GB. Needs Blender's Python, moderngl, glslang-tools, spirv-cross, ffmpeg, the .NET SDK and UNITY_CG (see Art/Handoff/look.py).
cd "$(dirname "$0")" && P="${PYTHON:-python3}" && mkdir -p play pictures
[ -f ../../Art/Den/work/poses.json ] || (cd ../../Tools/KidPoses && dotnet run) || exit 1
(cd poses && dotnet run) && rm -rf work/film && "$P" film.py sheet && "$P" film.py mouth || exit 1
for i in 0 1 2 3; do "$P" film.py part $i 4 & done; wait
"$P" film.py join
