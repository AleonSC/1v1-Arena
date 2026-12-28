#!/bin/sh
# All the pictures. ./run.sh, OUT=folder
cd "$(dirname "$0")"
python3 pictures.py heads && python3 pictures.py sheet
for p in room moves behind; do python3 pictures.py $p; done
