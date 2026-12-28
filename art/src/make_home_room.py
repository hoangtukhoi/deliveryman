"""Nền phòng trọ (PLAN_DOISONG.md mục 9) từ ảnh Gemini web.

Chạy:  python -X utf8 art/src/make_home_room.py
- art/raw/props/home-room_v1.png (1344 x 756) -> art/final/props/home-room.png (640 x 360, 40 màu riêng)
- xoá dấu ✦ của Gemini ở góc dưới phải bằng ô gạch bên cạnh
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

sys.path.insert(0, str(Path(__file__).parent))
from process_ai_sprite import ROOT  # noqa: E402

SRC, DST = ROOT / "art/raw/props/home-room_v1.png", ROOT / "art/final/props/home-room.png"


OUTLINE = (0x1f, 0x1a, 0x24)  # palette.json "outline", giống viền sprite ngoài đường


def _poly(pts, size=(640, 360)):
    m = Image.new("L", size, 0)
    ImageDraw.Draw(m).polygon(pts, fill=255)
    return np.asarray(m) > 0


def _not_wall(a, box):
    """Trong box (trên nền tường vàng): điểm không phải tường / bóng tường hồng = đồ vật (xám, đen, đỏ đậm)."""
    x0, y0, x1, y1 = box
    r, g, b = (a[..., i].astype(int) for i in range(3))
    lum = (r * 3 + g * 6 + b) / 10
    obj = ((r - b) < 55) | (lum < 120)
    m = np.zeros(a.shape[:2], bool)
    m[y0:y1, x0:x1] = obj[y0:y1, x0:x1]
    return m


def outline_furniture(im):
    """Viền đen 1 px quanh đồ đạc vẽ sẵn trong nền (chiếu, kệ bếp, móc treo), cho hợp với sprite có viền."""
    a = np.asarray(im).copy()
    mat = _poly([(101, 160), (205, 161), (181, 285), (58, 284)])
    shelf = _poly([(463, 112), (544, 112), (544, 177), (463, 177)]) | _not_wall(a, (468, 92, 540, 112))
    hook = _not_wall(a, (130, 55, 200, 128))
    out = a.copy()
    for m in (mat, shelf, hook):
        m = ndimage.binary_fill_holes(ndimage.binary_closing(m, iterations=1))
        lab, n = ndimage.label(m)
        for i in range(1, n + 1):  # bỏ vết nứt tường, đốm lẻ
            if (lab == i).sum() < 12:
                m[lab == i] = False
        ring = ndimage.binary_dilation(m) & ~m
        out[ring] = OUTLINE
    return Image.fromarray(out)


def main():
    im = Image.open(SRC).convert("RGB")
    a = np.asarray(im).astype(int).copy()
    # dấu ✦ (khoảng x 1195..1240, y 605..655): chép vùng cách 1 chu kỳ gạch sang trái
    per = 92
    a[600:660, 1190:1245] = a[600:660, 1190 - per:1245 - per]
    im = Image.fromarray(a.astype(np.uint8)).resize((640, 360), Image.BOX)
    # bảng màu chung làm lệch mũ xanh, gạch xanh ngọc: nền phòng dùng 40 màu rút từ chính ảnh, không chấm nhiễu
    out = im.quantize(40, method=Image.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
    out = outline_furniture(out)
    out.save(DST)
    out.resize((1280, 720), Image.NEAREST).save(ROOT / "art/work/home/home-room-x2.png")
    print("->", DST)


if __name__ == "__main__":
    main()
