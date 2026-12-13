#!/bin/bash
# Runs an editor method or the tests in batch mode.
# Usage: Tools/unity.sh method <Class.Method> | test <EditMode|PlayMode> [test filter]
cd "$(dirname "$0")/.." || exit 1
UNITY="/Applications/Unity/Hub/Editor/$(awk '/m_EditorVersion:/{print $2}' ProjectSettings/ProjectVersion.txt)/Unity.app/Contents/MacOS/Unity"
mkdir -p Logs TestResults
LOG="$PWD/Logs/$2.log"
case "$1" in
  method) "$UNITY" -batchmode -projectPath "$PWD" -executeMethod "$2" -quit -logFile "$LOG" ;;
  test) rm -f "TestResults/$2.xml"; "$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform "$2" ${3:+-testFilter "$3"} -testResults "$PWD/TestResults/$2.xml" -logFile "$LOG" ;;
  *) echo "Unknown command: $1"; exit 2 ;;
esac
CODE=$?
echo "exit $CODE (log: $LOG)"
exit $CODE
