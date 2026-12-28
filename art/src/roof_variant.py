"""Tạo biến thể mái ngói đỏ cho quán và nhà ống (mái bằng hoặc mái tôn), bằng cách phủ hoa văn ngói lấy từ quán ăn đã duyệt (shop-eatery).

Chạy:  python art/src/roof_variant.py
Xuất:  art/work/buildings/<tên>-tile.png cho từng quán trong ROOFS.

Hoa văn lấy thẳng từ art đã duyệt nên đúng palette, đúng cỡ pixel. Viền ngoài của quán giữ nguyên;
hàng cuối của mái thành mái hiên tối (brick-dark) để tách khỏi biển hiệu.
Thêm quán mới: đo hàng cuối của mái bằng (hàng ngay trên biển hiệu) rồi thêm vào ROOFS.
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
B = ROOT / "art/final/buildings"
OUT = ROOT / "art/work/buildings"

SRC = Image.open(B / "shop-eatery.png").convert("RGBA")
SRC_X0, SRC_PERIOD_X = 8, 20      # hoa văn ngói lặp mỗi 5 px theo chiều ngang, lấy 4 nhịp
SRC_Y0, SRC_Y1 = 1, 42            # mái quán ăn: hàng 1..42 (có cả nóc mái ở giữa)
SRC_PERIOD_Y = 4                  # mỗi hàng ngói cao 4 px
EAVE = (0x6E, 0x2E, 0x26, 255)    # brick-dark

# tên quán -> hàng cuối cùng của mái bằng
ROOFS = {"shop-milktea": 37, "shop-glass": 37, "shop-flower": 45, "shop-pharmacy": 53, "shop-grocery": 44,
         "tube-house-a": 67, "tube-house-b": 66}


def src_px(x, y):
    sx = SRC_X0 + (x % SRC_PERIOD_X)
    sy = SRC_Y0 + y
    while sy > SRC_Y1:  # mái cao hơn nguồn: lặp lại các hàng ngói cuối
        sy -= SRC_PERIOD_Y * 3
    return SRC.getpixel((sx, sy))


def variant(name, roof_end):
    src = B / f"{name}.png"
    if not src.exists():  # quán chưa duyệt: lấy bản đang làm
        src = OUT / f"{name}.png"
    im = Image.open(src).convert("RGBA")
    px = im.load()
    W = im.width

    def solid(x, y):
        return 0 <= x < W and 0 <= y < im.height and px[x, y][3] > 0

    # Bỏ phần nhô lên trên mép mái (bồn nước, máy lạnh nhô ra khỏi khối nhà):
    # mép trên mới = hàng đầu tiên phủ kín >= 90% bề ngang của MÁI (không tính kệ, bàn ghế chìa ra phía dưới),
    # hàng đó thành viền.
    widths = [sum(px[x, y][3] > 0 for x in range(W)) for y in range(roof_end + 1)]
    full = next(y for y, w in enumerate(widths) if w >= 0.9 * max(widths))
    if full > 0:
        for y in range(full):
            for x in range(W):
                px[x, y] = (0, 0, 0, 0)
        for x in range(W):
            if px[x, full][3]:
                px[x, full] = (0x1F, 0x1A, 0x24, 255)  # outline

    out = im.copy()
    op = out.load()
    for y in range(1, roof_end + 1):
        for x in range(W):
            if not solid(x, y):
                continue
            # giữ viền ngoài: pixel giáp nền trong suốt
            if not (solid(x - 1, y) and solid(x + 1, y) and solid(x, y - 1)):
                continue
            op[x, y] = EAVE if y == roof_end else src_px(x, y - 1)
    OUT.mkdir(parents=True, exist_ok=True)
    out.save(OUT / f"{name}-tile.png")
    return out


if __name__ == "__main__":
    for n, e in ROOFS.items():
        variant(n, e)
        print("ok", n)
