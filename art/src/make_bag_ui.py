"""Mẫu giao diện túi đồ: bảng gỗ cam, ô lõm đỏ mận (vẽ bằng code, không chép ảnh mẫu).
Ra: art/work/mock/bag-mock.png (phóng 2x để xem)
Chạy: python -X utf8 art/src/make_bag_ui.py"""
import json
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/work/mock"
OUT.mkdir(parents=True, exist_ok=True)


def C(h):
    return (h >> 16 & 255, h >> 8 & 255, h & 255, 255)


INK = C(0x4a1c24)       # nét viền ngoài
WOOD = C(0xc97b4c)      # gỗ cam
WOOD_L = C(0xe39a62)    # gỗ sáng (cạnh trên)
WOOD_D = C(0xa35a37)    # gỗ tối (rãnh trong)
SLOT = C(0x8c3d48)      # lòng ô
SLOT_D = C(0x6c2834)    # bóng trong ô (trên, trái)
SLOT_L = C(0x9e4a55)    # cạnh sáng đáy ô
RIM = C(0xb5683f)       # khung gỗ quanh ô
RIM_L = C(0xf0b27a)     # đốm sáng trên khung ô
SEL = C(0xffe08a)       # viền ô đang chọn
LOCK = C(0x5a2a30)

S = 38   # ô (icon 32 px + khung)
G = 2    # khe giữa ô
B = 7    # viền bảng


def rect(d, x0, y0, x1, y1, c):
    d.rectangle((x0, y0, x1, y1), fill=c)


def slot(d, x, y, state="open"):
    # khung gỗ nhỏ
    rect(d, x, y, x + S - 1, y + S - 1, INK)
    rect(d, x + 1, y + 1, x + S - 2, y + S - 2, RIM)
    for k in range(4, S - 4, 6):  # đốm sáng như vân gỗ ở cạnh trên
        rect(d, x + k, y + 1, x + k + 2, y + 1, RIM_L)
    rect(d, x + 1, y + S - 2, x + S - 2, y + S - 2, WOOD_D)
    # lòng ô lõm
    inner = LOCK if state == "locked" else SLOT
    rect(d, x + 3, y + 3, x + S - 4, y + S - 4, INK)
    rect(d, x + 4, y + 4, x + S - 5, y + S - 5, inner)
    if state != "locked":
        rect(d, x + 4, y + 4, x + S - 5, y + 5, SLOT_D)   # bóng mép trên
        rect(d, x + 4, y + 4, x + 5, y + S - 5, SLOT_D)   # bóng mép trái
        rect(d, x + 6, y + S - 6, x + S - 6, y + S - 6, SLOT_L)
    else:  # dấu cộng: mở rộng túi
        cx, cy = x + S // 2, y + S // 2
        rect(d, cx - 5, cy - 1, cx + 4, cy, RIM_L)
        rect(d, cx - 1, cy - 5, cx, cy + 4, RIM_L)
    if state == "sel":
        d.rectangle((x - 1, y - 1, x + S, y + S), outline=SEL)
        d.rectangle((x, y, x + S - 1, y + S - 1), outline=SEL)


def panel(cols, rows):
    W = B * 2 + cols * S + (cols - 1) * G
    H = B * 2 + rows * S + (rows - 1) * G
    im = Image.new("RGBA", (W + 2, H + 2), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # bảng gỗ bo góc 1 px
    rect(d, 1, 0, W, H + 1, INK)
    rect(d, 0, 1, W + 1, H, INK)
    rect(d, 1, 1, W, H, WOOD)
    rect(d, 2, 1, W - 1, 2, WOOD_L)                  # cạnh trên sáng
    rect(d, 1, H - 1, W, H, WOOD_D)                  # cạnh dưới tối
    rect(d, B - 3, B - 3, W - B + 4, H - B + 4, WOOD_D)  # rãnh trong
    rect(d, B - 2, B - 2, W - B + 3, H - B + 3, WOOD)
    return im, d


def digits(d, x, y, n):
    """số lượng bằng font pixel 3x5 (viền tối)"""
    F = {"0": "111101101101111", "1": "010110010010111", "2": "111001111100111", "3": "111001111001111",
         "4": "101101111001001", "5": "111100111001111", "6": "111100111101111", "7": "111001001001001",
         "8": "111101111101111", "9": "111101111001111"}
    s = str(n)
    x -= len(s) * 4
    for ch in s:
        bits = F[ch]
        for dy in range(-1, 6):
            for dx in range(-1, 4):
                on = lambda a, b: 0 <= a < 3 and 0 <= b < 5 and bits[b * 3 + a] == "1"
                if on(dx, dy):
                    d.point((x + dx, y + dy), fill=(255, 255, 255, 255))
                elif any(on(dx + i, dy + j) for i in (-1, 0, 1) for j in (-1, 0, 1)):
                    d.point((x + dx, y + dy), fill=INK)
        x += 4


def build():
    cols, rows = 8, 4
    # mẫu trống giống ảnh tham khảo
    empty, d = panel(cols, rows)
    for r in range(rows):
        for c in range(cols):
            slot(d, 1 + B + c * (S + G), 1 + B + r * (S + G))

    # mẫu có đồ: 20 ô mở, 4 ô khoá (+), ô thứ 3 đang chọn
    full, d = panel(cols, rows)
    icons = Image.open(ROOT / "art/final/icons/items-32.png").convert("RGBA")
    idx = json.loads((ROOT / "art/final/icons/items-32.json").read_text(encoding="utf-8"))["icons"]
    names = list(idx)[:14]
    counts = [3, 1, 2, 5, 1, 12, 2, 1, 4, 1, 1, 7, 2, 1]
    n_open = 28
    for i in range(rows * cols):
        r, c = divmod(i, cols)
        x, y = 1 + B + c * (S + G), 1 + B + r * (S + G)
        state = "locked" if i >= n_open else "sel" if i == 2 else "open"
        slot(d, x, y, state)
        if i < len(names):
            ix, iy, iw, ih = idx[names[i]]
            full.alpha_composite(icons.crop((ix, iy, ix + iw, iy + ih)), (x + 3, y + 3))
            if counts[i] > 1:
                digits(d, x + S - 4, y + S - 9, counts[i])

    pad = 12
    sheet = Image.new("RGBA", (empty.width + full.width + pad * 3, max(empty.height, full.height) + pad * 2), C(0xfdf3f0))
    sheet.alpha_composite(empty, (pad, pad))
    sheet.alpha_composite(full, (empty.width + pad * 2, pad))
    sheet = sheet.resize((sheet.width * 2, sheet.height * 2), Image.NEAREST)
    sheet.save(OUT / "bag-mock.png")
    print(OUT / "bag-mock.png", sheet.size)


build()
