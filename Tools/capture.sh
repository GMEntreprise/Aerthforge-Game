#!/bin/bash
# Plays the scene in the editor and refreshes Documentation/VisualQA.
rm -f "$(dirname "$0")/../Documentation/VisualQA/"*.png
"$(dirname "$0")/unity.sh" test PlayMode Aetherforge.Tests.VisualCapture.Capture
