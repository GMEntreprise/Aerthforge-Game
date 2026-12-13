#!/bin/bash
# Summary of the last test run. Usage: Tools/results.sh <EditMode|PlayMode>
python3 - "$(dirname "$0")/../TestResults/$1.xml" <<'P'
import sys, xml.etree.ElementTree as T
r = T.parse(sys.argv[1]).getroot()
print({k: r.get(k) for k in ("total", "passed", "failed", "skipped")})
for c in r.iter("test-case"):
    if c.get("result") == "Failed":
        print("FAILED", c.get("fullname"))
        print("   ", (c.findtext("failure/message") or "").strip()[:600].replace("\n", "\n    "))
        print("   ", (c.findtext("failure/stack-trace") or "").strip().split("\n")[0][:200])
P
