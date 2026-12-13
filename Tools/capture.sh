#!/bin/bash
# Plays the game in the editor and refreshes Documentation/VisualQA (Phase 01 and Phase 02 images and films).
set -e
root="$(cd "$(dirname "$0")/.." && pwd)"
out="$root/Documentation/VisualQA/Phase02"
rm -f "$root/Documentation/VisualQA/"*.png "$out/"*.png "$out/"*.mp4
rm -rf "$root/Logs/Films"
"$root/Tools/unity.sh" test PlayMode Aetherforge.Tests.VisualCapture.Capture
"$root/Tools/unity.sh" test PlayMode "Aetherforge.Tests.CreatorCapture.Capture;Aetherforge.Tests.CreatorCapture.Reloaded"
"$root/Tools/unity.sh" test PlayMode "Aetherforge.Tests.ValleyCapture.Capture;Aetherforge.Tests.ValleyCapture.Films"
for frames in "$root/Logs/Films/"*/; do
  name="$(basename "$frames")"
  ffmpeg -loglevel error -y -framerate 30 -i "$frames%04d.jpg" -c:v libx264 -pix_fmt yuv420p -crf 23 "$out/$name.mp4" </dev/null
done
ls "$out"
