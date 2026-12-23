#!/usr/bin/env python3
"""Subset the two Hoyo fonts to common characters + every character used in code.

Why: the full fonts are ~25MB each and ship in the APK. The subset keeps
GB2312 level-1 hanzi (3755 common characters), ASCII, kana, fullwidth
punctuation, plus every non-ASCII character found under Assets/_Game/Scripts
(so names outside the common set still render). Result is ~1.9MB per font.

Usage (run from repo root, needs fontTools: pip install fonttools):
    python3 Tools/subset-fonts.py <full-HoyoUiFont.ttf> <full-HoyoDisplayFont.ttf>

The full source fonts are NOT kept in the repo after subsetting; recover them
from git history (v49 or earlier) or the original font package, then re-run
this script whenever new copy introduces characters outside the common set.
Output overwrites Assets/_Game/Fonts/HoyoUiFont.ttf and HoyoDisplayFont.ttf.
"""
import os
import subprocess
import sys
import tempfile

OUT = [
    "Assets/_Game/Fonts/HoyoUiFont.ttf",
    "Assets/_Game/Fonts/HoyoDisplayFont.ttf",
]


def build_charset():
    chars = {chr(i) for i in range(32, 127)}
    for lead in range(0xB0, 0xD8):
        for trail in range(0xA1, 0xFF):
            try:
                chars.add(bytes([lead, trail]).decode("gb2312"))
            except UnicodeDecodeError:
                pass
    chars.update(chr(i) for i in range(0x3000, 0x3100))
    chars.update("，。！？、；：「」『』（）【】《》〈〉…—·～％℃°×÷±≤≥≠←→↑↓★☆●○■□▲△◆◇♥♠♣♦♪①②③④⑤⑥⑦⑧⑨⑩")
    for root, _dirs, files in os.walk("Assets/_Game/Scripts"):
        for name in files:
            if name.endswith(".cs"):
                with open(os.path.join(root, name), encoding="utf-8", errors="ignore") as fh:
                    chars.update(c for c in fh.read() if ord(c) > 127)
    for json_path in (
        "Assets/StreamingAssets/hotupdate_config.json",
        "LiveUpdate/hotupdate.json",
    ):
        if os.path.isfile(json_path):
            with open(json_path, encoding="utf-8", errors="ignore") as fh:
                chars.update(c for c in fh.read() if ord(c) > 127)
    return "".join(sorted(chars))


def main():
    if len(sys.argv) != 3:
        print(__doc__)
        return 2
    charset = build_charset()
    charset_path = os.path.join(tempfile.gettempdir(), "luo2-font-charset.txt")
    with open(charset_path, "w", encoding="utf-8") as fh:
        fh.write(charset)
    print("charset: %d characters" % len(charset))
    for i, src in enumerate(sys.argv[1:]):
        dst = OUT[i]
        before = os.path.getsize(src)
        subprocess.run(
            [
                sys.executable, "-m", "fontTools.subset", src,
                "--text-file=" + charset_path,
                "--output-file=" + dst,
                "--layout-features=*",
                "--name-IDs=*",
                "--notdef-glyph",
                "--notdef-outline",
                "--recommended-glyphs",
            ],
            check=True,
        )
        print("%s (%.1fMB) -> %s (%.2fMB)" % (src, before / 1e6, dst, os.path.getsize(dst) / 1e6))
    return 0


if __name__ == "__main__":
    sys.exit(main())
