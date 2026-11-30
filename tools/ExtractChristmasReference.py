"""Extract embedded data without executing any HTML or JavaScript.

Usage: python tools/ExtractChristmasReference.py input.html output_directory
Only writes into a new output directory. No Unity assets/settings are modified.
"""
import base64
import hashlib
import json
from pathlib import Path
import re
import sys
import zlib


def extract(source, destination):
    destination = Path(destination).resolve()
    destination.mkdir(parents=True, exist_ok=False)
    html = Path(source).read_text(encoding="utf-8")
    manifest = []
    for group in ("URL_MAP", "BIN_DATA", "TEXT_DATA", "SCRIPT_DATA"):
        match = re.search(r'<script id="__LAYA_' + group + r'"[^>]*>(.*?)</script>', html, re.S)
        if not match:
            raise ValueError("Missing embedded group: " + group)
        for name, value in json.loads(match[1]).items():
            target = (destination / group / name).resolve()
            if not target.is_relative_to(destination):
                raise ValueError("Unsafe embedded path: " + name)
            raw = base64.b64decode(value.split(",", 1)[1] if value.startswith("data:") else value, validate=True)
            if group != "URL_MAP":
                raw = zlib.decompress(raw, -15)
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(raw)
            manifest.append(dict(group=group, path=name, bytes=len(raw), sha256=hashlib.sha256(raw).hexdigest()))
    (destination / "manifest.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    return manifest


if __name__ == "__main__":
    records = extract(sys.argv[1], sys.argv[2])
    print("Extracted", len(records), "entries")
