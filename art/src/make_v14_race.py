"""Bản 1.4 "Đường đua": hình cho đường đua (PLAN_1.4.md).

Lấy từ bộ LimeZu Modern Exteriors 16x16 (F:\\modernexteriors-win):
  - cọc tiêu (Worksite Cone_1, Cone_2) dựng hai bên mép đường ở mỗi cổng chặng
  - cột gỗ của bảng Camping (Signboard_1) làm hai chân cổng xuất phát, nối dài cho cao hơn xe
Phần vẽ thêm (cùng cỡ điểm 1x, viền mực LimeZu): băng rôn caro đen trắng căng giữa hai cột, cờ đuôi nheo.

Ra: art/final/race/cone.png, cone-tall.png, arch.png (cổng 104 px, đặt neo đáy giữa, hai chân rơi trên vỉa hè),
    art/final/race/flag.png (cờ caro cắm ở trạm đăng ký), art/work/v14/race_x4.png (xem nhanh)
Chạy: python -X utf8 art/src/make_v14_race.py
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
LZ = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16")
OUT = ROOT / "art/final/race"
WORK = ROOT / "art/work/v14"
OUT.mkdir(parents=True, exist_ok=True)
WORK.mkdir(parents=True, exist_ok=True)

INK = (58, 58, 80, 255)
WHITE = (248, 246, 240, 255)
WHITE_D = (208, 208, 218, 255)
BLACK = (52, 50, 66, 255)
BLACK_L = (78, 76, 94, 255)
RED = (216, 70, 58, 255)
RED_D = (152, 40, 42, 255)


def crop_alpha(im):
    return im.crop(im.getbbox())


cone = crop_alpha(Image.open(LZ / "8_Worksite_Singles_16x16/ME_Singles_Worksite_16x16_Cone_1.png").convert("RGBA"))
cone.save(OUT / "cone.png")
cone2 = crop_alpha(Image.open(LZ / "8_Worksite_Singles_16x16/ME_Singles_Worksite_16x16_Cone_2.png").convert("RGBA"))
cone2.save(OUT / "cone-tall.png")

# ---------- cổng xuất phát ----------
sign = Image.open(LZ / "11_Camping_Singles_16x16/ME_Singles_Camping_16x16_Signboard_1.png").convert("RGBA")
post = sign.crop((21, 26, 29, 62))      # cột trái (gồm viền), 8 x 36
post_top = sign.crop((21, 26, 29, 34))  # đoạn lặp để nối dài
W, H = 104, 78
arch = Image.new("RGBA", (W, H))
PX = (4, W - 12)                        # hai chân: tâm cách nhau 92 px, đường 64 px + vỉa hè
for px in PX:
    y = H - post.height
    arch.alpha_composite(post, (px, y))
    for k in range(3):                  # nối cột cao thêm 24 px
        y -= post_top.height
        arch.alpha_composite(post_top, (px, y))
top = H - post.height - 3 * post_top.height  # đỉnh cột

# băng rôn caro: 2 hàng ô 6 px, viền mực, đổ bóng dưới
bx0, bx1, by0 = 2, W - 2, top + 2
bh = 2 * 6 + 2
px = arch.load()
for y in range(by0, by0 + bh + 2):
    for x in range(bx0, bx1):
        edge = y in (by0, by0 + bh + 1) or x in (bx0, bx1 - 1)
        if edge:
            px[x, y] = INK
            continue
        cx, cy = (x - bx0 - 1) // 6, (y - by0 - 1) // 6
        dark = (cx + cy) % 2 == 1
        shade = y == by0 + bh  # hàng dưới cùng tối hơn
        px[x, y] = (BLACK if not shade else INK) if dark else (WHITE if not shade else WHITE_D)
        if dark and y == by0 + 1:
            px[x, y] = BLACK_L
# dây cờ đuôi nheo dưới băng rôn
fy = by0 + bh + 2
for i, x in enumerate(range(bx0 + 4, bx1 - 4, 8)):
    col, cold = (RED, RED_D) if i % 2 == 0 else ((240, 180, 58, 255), (176, 120, 32, 255))
    for j in range(5):
        for k in range(-(4 - j) // 1, (4 - j) + 1):
            xx = x + k // 1
            if 0 <= xx < W and abs(k) <= (4 - j) * 0.6:
                px[xx, fy + j] = cold if j == 4 - 0 or abs(k) >= (4 - j) * 0.6 - 0.5 else col
    px[x, fy + 5] = INK
arch.save(OUT / "arch.png")

# ---------- cờ caro cắm ở trạm đăng ký ----------
flag = Image.new("RGBA", (20, 34))
fp = flag.load()
for y in range(2, 34):           # cán cờ
    fp[1, y] = INK
    fp[2, y] = (200, 200, 210, 255)
    fp[3, y] = INK
fp[2, 1] = INK
for y in range(2, 15):
    for x in range(4, 19):
        if y in (2, 14) or x == 18:
            fp[x, y] = INK
        else:
            dark = ((x - 4) // 4 + (y - 3) // 4) % 2 == 1
            fp[x, y] = BLACK if dark else WHITE
flag.save(OUT / "flag.png")

# xem nhanh
prev = Image.new("RGBA", (W + 80, H + 4), (96, 96, 110, 255))
prev.alpha_composite(arch, (0, 2))
prev.alpha_composite(cone, (W + 6, H - cone.height))
prev.alpha_composite(cone2, (W + 26, H - cone2.height))
prev.alpha_composite(flag, (W + 50, H - flag.height))
prev.resize((prev.width * 4, prev.height * 4), Image.NEAREST).save(WORK / "race_x4.png")
print("ok", arch.size, cone.size, cone2.size)
