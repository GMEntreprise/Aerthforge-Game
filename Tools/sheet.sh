#!/bin/bash
# Contact sheet (2 x 2) of review images. Usage: Tools/sheet.sh <output.png> <image> <image> <image> <image>
OUT=$1; shift
F="[0]scale=1000:562[a];[1]scale=1000:562[b];[2]scale=1000:562[c];[3]scale=1000:562[d];[a][b]hstack[x];[c][d]hstack[y];[x][y]vstack"
ffmpeg -v error -y -i "$1" -i "$2" -i "$3" -i "$4" -filter_complex "$F" "$OUT" </dev/null
