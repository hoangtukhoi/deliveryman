"""Tách sheet đồ vật Bãi Sông Lau (Gemini, nền magenta 4x3) thành sprite theo Art Bible: đúng chiều cao đích (px 1x),
ép bảng màu, viền 1 px. Ra art/final/props/river/<tên>.png.  Chạy: python art/src/make_river_props.py"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
from process_ai_sprite import process, subject_mask, BG  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
RAW = ROOT / "art/raw/props/river/river-props_v1.png"
OUT = ROOT / "art/final/props/river"
TMP = ROOT / "art/work/river-props"
# tên, chiều cao đích (px ở 1x), giữ mảnh rời
ITEMS = [("shack", 58, False), ("tires", 24, False), ("scrap", 20, True), ("barrels", 22, True),
         ("fridge", 28, False), ("crates", 24, True), ("boat", 38, False), ("bush", 22, False),
         ("rocks", 16, True), ("reeds", 26, True), ("bike", 16, True), ("bottles", 13, True)]

im = Image.open(RAW).convert("RGB")
W, H = im.size
cw, ch = W // 4, H // 3
TMP.mkdir(parents=True, exist_ok=True)
for k, (name, target, parts) in enumerate(ITEMS):
    cx, cy = k % 4, k // 4
    cell = im.crop((cx * cw + 4, cy * ch + 4, (cx + 1) * cw - 4, (cy + 1) * ch - 4))
    p = TMP / (name + ".png")
    cell.save(p)
    m = subject_mask(np.asarray(cell).astype(float), np.array(BG["magenta"]), parts)
    ys = np.where(m.any(1))[0]
    block = max(1, round((ys.max() - ys.min() + 1) / target))
    r = process(p, OUT / (name + ".png"), block=block, keep_parts=parts, exclude=("teal-dark", "teal", "teal-light", "purple-dark", "purple", "neon-pink", "pink-dark", "pink", "pink-light"))
    print(name, r)
