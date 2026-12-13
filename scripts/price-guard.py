#!/usr/bin/env python3
# copy of chargehand scripts/price-guard.py, ADR 0110
"""Fails when a second model price table appears (ADR 0110).

A price row is a model name and at least two rate fields with numbers, in one block of lines (no blank line between):
    "sonnet": { "input": 3, "output": 15 }     usd_per_mtok = 3      {"match": /opus/, rates(5, 25, 0.5)}
    "soniox": { "audio_input_per_million": N, "text_input_per_million": N }     (speech engines: audio_/text_ rates, usd_per_hour)
The one table is prices/models.json; docs, ADRs and this script are exempt. Pass a repo root (default: cwd).
Other repos run this same file against themselves; it needs only python3 and git.
"""
import re
import subprocess
import sys

MODEL = re.compile(r"\b(opus|sonnet|haiku|fable|mythos|claude-[a-z]+-\d|gpt-?\d|gpt-oss|gemini|grok|llama|mistral|deepseek|qwen|kimi|soniox)", re.I)
RATE = re.compile(r"""["']?\b((?:input|output|prompt|completion)(?:_?(?:cost|price|per)\w*)?|cache_?read|cache_?write(?:_?(?:5m|1h))?|cache_creation|(?:audio|text)_?(?:input|output)_?per_?m(?:tok|illion)?|usd_?per_?hour|usd_?per_?m(?:tok|illion)?|per_?m(?:tok|illion))\b["']?\s*[:=]\s*["']?\$?(?!0(?![.\d]))\d""", re.I)
RATES_CALL = re.compile(r"\brates?\(\s*\d")
NUM = r"\d+(?:\.\d+)?(?:e-?\d+)?m?"
POSITIONAL = re.compile(r"(?<!rgb)(?<!rgba)(?<!hsl)(?<!hsla)(?<!oklch)(?<!oklab)(?<!lab)(?<!lch)(?<!hwb)\(\s*(?!0\s*,\s*0\s*,\s*0\s*,\s*0)" + NUM + r"\s*,\s*" + NUM + r"\s*,\s*" + NUM + r"\s*,\s*" + NUM)
EXEMPT = re.compile(r"(^|/)(prices/models\.json|scripts/price-guard\.py|docs/|tests?/|fixtures?/|evals/|__tests__/|CHANGELOG|.*\.md$|.*\.lock$|.*\.snap$|.*\.(test|spec)\.[a-z]+$)")


def tracked(root):
    out = subprocess.run(["git", "-C", root, "ls-files", "-z"], capture_output=True, check=True).stdout
    return [p for p in out.decode().split("\0") if p and not EXEMPT.search(p)]


def block(lines, i):
    """The run of non-blank lines around line i: one table row or one table, wherever the file puts its blank lines."""
    a = i
    while a > 0 and lines[a - 1].strip():
        a -= 1
    b = i
    while b + 1 < len(lines) and lines[b + 1].strip():
        b += 1
    return lines[a:b + 1]


def scan(root):
    found = []
    for path in tracked(root):
        try:
            lines = open(f"{root}/{path}", encoding="utf-8").read().split("\n")
        except (UnicodeDecodeError, OSError):
            continue
        for i, line in enumerate(lines):
            if not MODEL.search(line):
                continue
            window = "\n".join(block(lines, i))
            keys = {m.group(1).lower() for m in RATE.finditer(window)}
            if len(keys) >= 2 or (keys and RATES_CALL.search(window)) or RATES_CALL.search(line) or POSITIONAL.search(window):
                found.append(f"{path}:{i + 1}: {line.strip()[:100]}")
                break
    return found


if __name__ == "__main__":
    root = sys.argv[1] if len(sys.argv) > 1 else "."
    hits = scan(root)
    for h in hits:
        print(h)
    if hits:
        print(f"price-guard: {len(hits)} file(s) hold a model price table; read prices/models.json (GET /v1/prices) instead (ADR 0110)", file=sys.stderr)
    sys.exit(1 if hits else 0)
