"""Dù (ô) cho người đi bộ khi mưa, vẽ bằng code. Nhìn ngang hơi chếch như sprite người đi bộ.

Chạy:  python art/src/make_umbrella.py  ->  art/final/props/umbrella.png (3 màu xếp ngang, mỗi ô 16 × 10)
Màu: đỏ, xanh dương, vàng (không dùng teal: dành cho người chơi). Neo ở đáy cán (giữa, hàng cuối).
"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]
rgb = lambda n: tuple(int(PAL[n][i:i + 2], 16) for i in (1, 3, 5)) + (255,)

# h sáng, m chính, d tối (bên phải, đèn từ trên-trái), # viền, | cán
MAP = [
    "......####......",
    "....##hhmm##....",
    "...#hhhmmmdd#...",
    "..#hhhmmmmddd#..",
    ".#hhmmmmmmmddd#.",
    ".#mmmmmmmmmddd#.",
    ".##############.",
    ".......|........",
    ".......|........",
    ".......#........",
]
SETS = [("red-light", "red", "red-dark"), ("glass", "blue", "blue-dark"), ("wall-yellow-light", "wall-yellow", "wall-yellow-dark")]


def main():
    W, H = len(MAP[0]), len(MAP)
    sheet = Image.new("RGBA", (W * len(SETS), H))
    for k, (h, m, d) in enumerate(SETS):
        col = {"#": rgb("outline"), "|": rgb("outline"), "h": rgb(h), "m": rgb(m), "d": rgb(d)}
        for y, row in enumerate(MAP):
            assert len(row) == W
            for x, ch in enumerate(row):
                if ch in col:
                    sheet.putpixel((k * W + x, y), col[ch])
    out = ROOT / "art/final/props/umbrella.png"
    sheet.save(out)
    sheet.resize((sheet.width * 8, sheet.height * 8), Image.NEAREST).save(ROOT / "art/work/umbrella_x8.png")
    print("ok", out, sheet.size)


if __name__ == "__main__":
    main()
