#!/bin/bash
# Rebuilds the scene, runs PlayMode tests and refreshes the captures. Stops at the first broken stage.
cd "$(dirname "$0")/.." || exit 1
Tools/unity.sh method Aetherforge.EditorTools.SetupMenu.CreateAll </dev/null || { grep -E "error CS|Exception" Logs/*CreateAll.log | sort -u | head; exit 1; }
Tools/unity.sh test PlayMode </dev/null; python3 Tools/results.py TestResults/PlayMode.xml
cp TestResults/PlayMode.xml TestResults/PlayMode-suite.xml
Tools/capture.sh </dev/null; python3 Tools/results.py TestResults/PlayMode.xml
