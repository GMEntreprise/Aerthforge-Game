#!/usr/bin/env python3
"""Prints a short summary of a Unity test result file."""
import sys
import xml.etree.ElementTree as ET

root = ET.parse(sys.argv[1]).getroot()
print({k: root.get(k) for k in ("total", "passed", "failed", "skipped", "duration")})
for case in root.iter("test-case"):
    if case.get("result") == "Failed":
        print("FAIL", case.get("fullname"), "|", (case.findtext("failure/message") or "").strip()[:300])
