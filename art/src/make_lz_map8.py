"""Bản 1.7c: hình cho map 8 Phố Noel (mở mùa Giáng Sinh). Toàn bộ cắt từ LimeZu Modern Interiors, bộ 15_Christmas
(đồ trong nhà nhưng đặt ngoài phố được: cây thông, hộp quà, lính kẹp hạt dẻ, tuần lộc, ghế ông già Noel). Không vẽ tay.
Nhà, cây thường dùng lại bộ thị trấn Hội Phố (đã là LimeZu).
Ra: art/final/props/m8/<tên>.png
Chạy: python -X utf8 art/src/make_lz_map8.py"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
XM = Path("F:/moderninteriors-win/1_Interiors/16x16/Theme_Sorter_Singles/15_Christmas_Singles")
OUT = ROOT / "art/final/props/m8"
OUT.mkdir(parents=True, exist_ok=True)

PICK = {  # số trong bộ singles -> tên
    "tree-plain": 1, "tree-1": 2, "tree-2": 3, "tree-3": 4, "tree-4": 5,
    "tree-s1": 12, "tree-s2": 13, "tree-s3": 14, "tree-s4": 15,
    "gifts-1": 21, "gifts-2": 22, "gift-1": 24, "gift-2": 25, "gift-3": 26, "gift-4": 27,
    "wreath-1": 59, "wreath-2": 60, "wreath-3": 62,
    "nut-1": 69, "nut-2": 70, "nut-3": 71, "nut-4": 72, "nut-5": 73, "nut-6": 74,
    "deer-1": 84, "deer-2": 85, "throne": 88, "sack": 89, "sack-full": 90,
    "globe": 101, "gingerbread": 103, "candle": 31,
}
for name, n in PICK.items():
    im = Image.open(XM / f"Christmas_SIngles_{n}.png").convert("RGBA")
    im.crop(im.getbbox()).save(OUT / f"{name}.png")
print("ok", len(PICK))
