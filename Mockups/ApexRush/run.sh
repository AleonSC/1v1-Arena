#!/bin/sh
# Tracks, test races and pictures, all four at once. ./run.sh [scale]
cd "$(dirname "$0")" && python3 patch.py && cd work && dotnet build -c Release -v q --nologo || exit 1
[ -f noise.bin ] || dotnet bin/Release/net8.0/Tracks.dll dump city . || exit 1
for t in harbour pass mesa orbit; do dotnet bin/Release/net8.0/Tracks.dll dump $t . & done; wait
for t in harbour pass mesa orbit; do dotnet bin/Release/net8.0/Tracks.dll check $t & done; wait
cd .. && node sheets.js ${1:-1}
