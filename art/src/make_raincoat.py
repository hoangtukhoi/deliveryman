"""Xe shipper mặc áo mưa cánh dơi (khi đã mua "Bạt + áo mưa" và trời mưa), vẽ bằng code đè lên xe đã duyệt.

Chạy:  python art/src/make_raincoat.py
Xuất:  art/work/vehicles/shipper-bike-raincoat.png (20 × 36, cùng khung với shipper-bike.png)
       art/work/anim/shipper-bike-raincoat-{lean,brake,idle,crash}/  (chạy lại 4 script animation với xe áo mưa làm gốc)
       art/work/raincoat_preview_x6.png

Áo mưa: nhựa xanh bạc hà (teal-light), bóng trắng bên trái (đèn từ trên-trái), tối teal bên phải,
trùm từ vai qua lưng, yên và kín cả thùng hàng (mép thùng vẫn lộ thành vạch teal-dark), hai vạt trước
phủ lên tay tới tay lái, viền cam ở hai góc trước và mép sau. Mũ teal, đầu xe, gương, đèn hậu giữ nguyên.
Toạ độ đo trên art/final/vehicles/shipper-bike.png (20 × 36).
"""
import importlib
import json
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).parent))
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]
rgb = lambda n: tuple(int(PAL[n][i:i + 2], 16) for i in (1, 3, 5)) + (255,)
SRC = ROOT / "art/final/vehicles/shipper-bike.png"
OUT = ROOT / "art/work/vehicles/shipper-bike-raincoat.png"

# '?' = giữ pixel gốc; '#' viền; L teal-light, T teal, D teal-dark, W white, O orange
COL = {"#": "outline", "L": "teal-light", "T": "teal", "D": "teal-dark", "W": "white", "O": "orange"}
MAP = {
    12: "...#OO????????OO#...",
    13: "...#LL#??????#LT#...",
    14: "...#LL#??????#TT#...",
    15: "...#LLL??????LLT#...",
    16: "....#LLLDDDDLLT#....",
    17: "....#WLLLLLLLTT#....",
    18: "....#WLLLLLLLTT#....",
    19: "....#LLWLLLLLTT#....",
    20: "....#LLWLLLLLTT#....",
    21: "....#LLLLLLLTTD#....",
    22: ".....#LLLLLLTT#.....",
    23: ".....#LLLLLLTT#.....",
    24: ".....#DDDDDDDD#.....",
    25: ".....#LWWLLLTT#.....",
    26: ".....#LLLLLLTT#.....",
    27: ".....#LLLLLLTT#.....",
    28: ".....#LLLLLTTD#.....",
    29: ".....#TTTTTTTD#.....",
    30: ".....#OOOOOOOO#.....",
}


def build():
    im = Image.open(SRC).convert("RGBA")
    px = im.load()
    for y, row in MAP.items():
        assert len(row) == im.width, (y, len(row))
        for x, ch in enumerate(row):
            if ch in ".?":
                continue
            px[x, y] = rgb(COL[ch])
    OUT.parent.mkdir(parents=True, exist_ok=True)
    im.save(OUT)
    return im


def anims():
    """Chạy lại các script frame với xe áo mưa làm gốc, xuất sang thư mục -raincoat-."""
    for mod, name in [("make_lean_frames", "lean"), ("make_brake_frames", "brake"),
                      ("make_idle_frames", "idle"), ("make_crash_frames", "crash")]:
        m = importlib.import_module(mod)
        m.SRC = OUT
        m.OUT = ROOT / f"art/work/anim/shipper-bike-raincoat-{name}"
        m.main()


def preview(base):
    tiles = [Image.open(SRC).convert("RGBA"), base]
    for name in ("lean", "brake", "idle"):
        tiles.append(Image.open(ROOT / f"art/work/anim/shipper-bike-raincoat-{name}/f1.png").convert("RGBA"))
    W = sum(t.width for t in tiles) + 4 * (len(tiles) + 1)
    sheet = Image.new("RGBA", (W, 44), rgb("asphalt"))
    x = 4
    for t in tiles:
        sheet.paste(t, (x, 4), t)
        x += t.width + 4
    sheet.resize((sheet.width * 6, sheet.height * 6), Image.NEAREST).save(ROOT / "art/work/raincoat_preview_x6.png")


if __name__ == "__main__":
    b = build()
    anims()
    preview(b)
    print("ok", OUT)
