"""Bản 1.6 "Dạo phố": mèo phố. Sprite mèo nằm vẫy đuôi của LimeZu Interiors (3_Animated_objects/animated_cat, 12 khung 48x16),
đổi màu lông thành 5 bộ. Không vẽ tay: chỉ thay 5 tông màu thân, giữ viền và bóng của bộ.
Ra: art/final/props/cat-<lông>.png (dải 12 khung 48x16, cho ngoài phố), art/final/props/room2-meo-<mã mèo>.png (1 khung, nằm trong phòng trọ).
Chạy: python -X utf8 art/src/make_lz_cats_v16.py

BỎ TỪ BẢN 2.0: mèo giờ lấy ở make_cats_v20.py, make_cats_v21.py, meo_moi.py. Chạy lại file này là đè mèo kiểu cũ lên mèo mới."""
raise SystemExit("bỏ từ bản 2.0, dùng make_cats_v20.py / make_cats_v21.py / meo_moi.py")
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC = Path("F:/moderninteriors-win/3_Animated_objects/16x16/spritesheets/animated_cat.png")
OUT = ROOT / "art/final/props"

BODY = [(157, 163, 183), (139, 139, 171), (108, 110, 133), (86, 89, 114), (70, 70, 94)]  # sáng -> tối
COATS = {
    "xam": BODY,
    "cam": [(246, 190, 110), (230, 150, 70), (190, 110, 50), (150, 80, 40), (120, 60, 35)],
    "mun": [(96, 94, 108), (74, 72, 86), (58, 56, 70), (48, 46, 60), (40, 38, 52)],
    "trang": [(252, 250, 246), (234, 232, 228), (206, 202, 200), (176, 172, 176), (146, 142, 152)],
    "kem": [(242, 224, 192), (226, 202, 162), (192, 162, 126), (152, 122, 96), (118, 92, 76)],
}
# mã mèo -> lông (khớp Cats.cs)
CATS = {"muop": "cam", "ba-tam": "trang", "mun": "mun", "tro": "xam", "dai-ca": "xam",
        "bong": "trang", "ca-kho": "cam", "muoi": "kem", "sushi": "kem", "boss": "mun"}

src = Image.open(SRC).convert("RGBA")
for coat, ramp in COATS.items():
    m = {BODY[i]: ramp[i] for i in range(5)}
    im = src.copy()
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a and (r, g, b) in m:
                px[x, y] = m[(r, g, b)] + (a,)
    im.save(OUT / f"cat-{coat}.png")
    for cid, c in CATS.items():
        if c == coat:
            fr = im.crop((0, 0, 48, 16)); fr.crop(fr.getbbox()).save(OUT / f"room2-meo-{cid}.png")
print("xong", len(COATS), "bộ lông,", len(CATS), "mèo")
