#!/bin/bash
# Rebuilds both scenes, runs every test suite and refreshes the captures. Stops at the first broken stage.
cd "$(dirname "$0")/.." || exit 1
Tools/unity.sh method Aetherforge.EditorTools.SetupMenu.CreateAll </dev/null || { grep -E "error CS|Exception" Logs/*CreateAll.log | sort -u | head; exit 1; }
(cd Tools/DomainTests && dotnet test) || exit 1
Tools/unity.sh test EditMode </dev/null; Tools/results.sh EditMode
Tools/unity.sh test PlayMode </dev/null; Tools/results.sh PlayMode
cp TestResults/PlayMode.xml TestResults/PlayMode-suite.xml
Tools/capture.sh </dev/null; Tools/results.sh PlayMode
