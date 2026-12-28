"""Bản 1.8: máy gacha (máy trứng nhựa) ở ga Sao Mai. TỰ VẼ (LimeZu không có máy gacha),
theo style LimeZu: cỡ 16px, viền tím xám (58,58,80), đúng bảng màu máy bán nước Subway của LimeZu, sáng từ trái trên.
User duyệt style "giống LimeZu" ngày 2026-12-20.
Ra: art/final/props/gacha.png (18x34) và gacha-lit.png (đèn bảng hiệu sáng, dùng khi trúng).
Chạy: python -X utf8 art/src/draw_gacha_v18.py"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
O = (58, 58, 80, 255)      # viền LimeZu
o = (70, 70, 94, 255)
S = (157, 163, 183, 255)   # kim loại
s = (108, 110, 133, 255)
sh = (86, 89, 114, 255)
K = (40, 40, 58, 255)      # lỗ tối
G = (196, 226, 242, 255)   # kính
g = (150, 192, 220, 255)
W = (255, 255, 255, 255)
R = (214, 60, 58, 255)     # thân đỏ
r = (168, 43, 45, 255)
rr = (107, 56, 59, 255)
L = (255, 133, 117, 255)
Y = (242, 178, 43, 255)
y = (237, 147, 30, 255)
B = (80, 167, 232, 255)
b = (101, 198, 245, 255)
P = (255, 150, 190, 255)
N = (118, 196, 86, 255)
V = (160, 110, 220, 255)
SHADOW = (58, 58, 80, 100)
WID, HEI = 18, 34


def draw(lit):
    im = Image.new("RGBA", (WID, HEI), (0, 0, 0, 0))
    px = im.load()

    def put(x, y_, c):
        if 0 <= x < WID and 0 <= y_ < HEI:
            px[x, y_] = c

    # --- vòm kính: hình tròn tâm (8.5, 10.5) bán kính 7.2, cắt ở dòng 16
    cx, cy, rad = 8.5, 10.5, 7.2
    inside = lambda x, y_: (x + .5 - cx) ** 2 + (y_ + .5 - cy) ** 2 <= rad * rad
    for y_ in range(3, 17):
        for x in range(WID):
            if inside(x, y_):
                put(x, y_, G if x < 13 else g)
    # trứng nhựa chất đầy nửa dưới vòm: bi tròn 4x4 bo góc, tô màu đặc, 1 chấm sáng trái trên, đáy tối hơn
    dark = {Y: y, B: (52, 120, 190, 255), R: r, P: (214, 100, 150, 255), N: (70, 150, 60, 255), V: (110, 70, 170, 255)}
    cols = [Y, B, R, P, N, V]
    k = 0
    for row, y0 in enumerate((12, 9, 6)):
        for x0 in range(-1 + (row % 2) * 2, 16, 4):
            c = cols[(k * 5 + row) % 6]; k += 1
            for dy in range(4):
                for dx in range(4):
                    x, y_ = x0 + dx, y0 + dy
                    if not inside(x, y_) or y_ > 15 or (dx in (0, 3) and dy in (0, 3)):
                        continue
                    put(x, y_, dark[c] if dy == 3 or dx == 3 else c)
            if inside(x0 + 1, y0 + 1):
                put(x0 + 1, y0 + 1, W)
    # bóng sáng trên kính (trái trên)
    for (x, y_) in ((4, 5), (3, 6), (3, 7), (5, 4), (6, 4)):
        put(x, y_, W)
    # viền vòm
    for y_ in range(2, 17):
        for x in range(WID):
            if not inside(x, y_) and any(inside(x + dx, y_ + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                put(x, y_, O)
    # --- nắp đỏ trên đỉnh
    for x in range(6, 12):
        put(x, 1, O)
    for x in range(5, 13):
        put(x, 2, O if x in (5, 12) else (L if x < 8 else R))
    put(7, 0, O); put(8, 0, O); put(9, 0, O); put(10, 0, O)
    put(8, 1, L); put(9, 1, R)

    # --- cổ kim loại
    for x in range(1, 17):
        put(x, 16, O if x in (1, 16) else (S if x < 12 else s))
        put(x, 17, O if x in (1, 16) else sh)
    # --- thân đỏ dòng 18..30
    for y_ in range(18, 31):
        for x in range(1, 17):
            if x in (1, 16):
                c = O
            elif x == 2:
                c = L
            elif x >= 14:
                c = r
            else:
                c = R
            put(x, y_, c)
    # bảng hiệu vàng (sáng hơn khi trúng)
    sign, sign2 = ((W, Y) if lit else (Y, y))
    for x in range(3, 15):
        put(x, 18, O)
        put(x, 21, O)
        for y_ in (19, 20):
            put(x, y_, sign if (x + y_) % 3 else sign2)
    for x in (4, 6, 7, 9, 11, 12):  # "chữ" trên bảng
        put(x, 19 + (x % 2), rr)
    # núm vặn tròn
    kx, ky = 7, 25
    for dy in range(-2, 3):
        for dx in range(-2, 3):
            d = dx * dx + dy * dy
            if d <= 5:
                put(kx + dx, ky + dy, O if d >= 4 else (S if dx + dy < 0 else s))
    for dx in (-1, 0, 1):
        put(kx + dx, ky, K)  # tay vặn
    put(kx - 1, ky - 1, W)
    # khe bỏ xu
    for y_ in (23, 24, 25):
        put(12, y_, K)
    put(11, 23, O); put(13, 23, O); put(12, 22, O)
    put(11, 24, s); put(13, 24, s); put(11, 25, s); put(13, 25, s); put(12, 26, s)
    # lỗ ra trứng
    for x in range(5, 12):
        put(x, 27, O)
        put(x, 28, S if x < 9 else s)
        put(x, 29, K)
        put(x, 30, K)
    put(4, 28, O); put(4, 29, O); put(4, 30, O); put(12, 28, O); put(12, 29, O); put(12, 30, O)
    if lit:
        put(9, 30, P); put(10, 30, W)  # trứng vừa rơi ra
    # --- đế
    for x in range(0, 18):
        put(x, 31, O)
        put(x, 32, O if x in (0, 17) else (sh if x < 13 else o))
        put(x, 33, O)
    # bóng đổ nhạt bên phải
    for y_ in range(18, 31):
        if px[17, y_][3] == 0:
            put(17, y_, SHADOW)
    return im


out = ROOT / "art/final/props"
draw(False).save(out / "gacha.png")
draw(True).save(out / "gacha-lit.png")
print("ok")
