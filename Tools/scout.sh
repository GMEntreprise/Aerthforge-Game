#!/bin/bash
# Captures review views and assembles two contact sheets in Logs/Scout.
cd "$(dirname "$0")/.." || exit 1
Tools/unity.sh method Aetherforge.EditorTools.Screenshots.Scout </dev/null
grep -E "error CS|Exception|Shader error" Logs/*Scout.log | sort | uniq -c | head
cd Logs/Scout || exit 1
F="[0][1]hstack[a];[2][3]hstack[b];[a][b]vstack,scale=2000:-1"
ffmpeg -v error -y -i arrival.png -i square.png -i aerial.png -i bridge.png -filter_complex "$F" sheet1.png </dev/null
ffmpeg -v error -y -i workshop.png -i inn.png -i arch.png -i viewpoint.png -filter_complex "$F" sheet2.png </dev/null
