#!/bin/bash
# Re-photographs the wooden parts of a stylised trim atlas (phase 2.8):
#   Tools/rephotograph_trim.sh <atlas.png> <wood scan _diff.jpg> <out.png> [tint]
# The atlas keeps its layout (plank edges, carvings, studs): its local light and shade is kept as a "structure"
# layer, and the flat painted colour of every wood-coloured pixel is replaced by the photographed grain.
# Non-wood pixels (metal, wicker, cloth) are left as they are. Requires ImageMagick 7.
set -e
atlas="$1"; scan="$2"; out="$3"; tint="${4:-#B29A82}"
tmp="$(mktemp -d)"
size=$(magick identify -format "%w" "$atlas")
# Photographed grain detail, laid horizontally and tiled twice: the scan divided by its own blur, so that only the
# fibres, knots and cracks remain (around 1.0), not its colour.
magick "$scan" -rotate 90 -resize $((size / 2))x$((size / 2))! -write mpr:t +delete -size ${size}x${size} tile:mpr:t \
  -colorspace Gray \( +clone -blur 0x12 \) -compose DivideSrc -composite "$tmp/detail.png"
# The atlas's own colour, muted towards aged oak: it keeps every plank edge, carving and shadow of the layout.
# Blurred first, so that the painted cartoon grain lines vanish and only plank shapes and shading remain.
magick "$atlas" -blur 0x4 -modulate 72,40 \( +clone -fill "$tint" -colorize 100 \) -compose Multiply -composite -evaluate Multiply 1.45 "$tmp/base.png"
# Wood mask: warm, saturated pixels (orange to brown hues), above the bottom strip (wicker) of the atlas.
magick "$atlas" -colorspace HSL -separate "$tmp/hsl_%d.png"
magick "$tmp/hsl_0.png" -fx "(u > 0.02 && u < 0.14 && j < h * ${maxrow:-0.86}) ? 1 : 0" "$tmp/hue.png"
magick "$tmp/hsl_1.png" -threshold 22% "$tmp/sat.png"
magick "$tmp/hue.png" "$tmp/sat.png" -compose Multiply -composite -blur 0x1 "$tmp/mask.png"
magick "$tmp/base.png" "$tmp/detail.png" -compose Multiply -composite "$tmp/wood.png"
magick "$atlas" "$tmp/wood.png" "$tmp/mask.png" -compose Over -composite PNG24:"$out"
rm -rf "$tmp"
echo "wrote $out"
