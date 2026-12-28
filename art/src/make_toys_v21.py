"""Bản 2.1 đợt 2: hình động cho đồ trong phòng xài được (Toys.cs) và bong bóng cảm xúc. Tất cả CẮT từ LimeZu Modern Interiors (đã mua, bắt buộc credit), không vẽ tay.

Ra:
  art/final/anim/toy/<mã món>.png   dải khung bằng nhau xếp ngang, canh khớp với hình đứng yên props/room2-<mã>.png (cùng tâm, cùng đáy)
  art/final/props/buom21.png        bướm 6 màu, mỗi màu một hàng: 4 khung bay, 4 khung đậu
  art/final/props/emo21.png         bong bóng cảm xúc 16x16, mỗi loại 2 khung, thứ tự EMO
  art/work/v21/xem/toys.png         bảng xem thử: hình đứng yên | từng khung
Chạy:  python -X utf8 art/src/make_toys_v21.py   rồi  python -X utf8 art/work/v21/sync.py
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
OUT, XEM = ROOT / "art/final", ROOT / "art/work/v21/xem"
AN = Path("F:/moderninteriors-win/3_Animated_objects/16x16/spritesheets")
UI = Path("F:/moderninteriors-win/4_User_Interface_Elements/UI_thinking_emotes_animation_16x16.png")

# mã món: (file, rộng khung, các khung dùng; None = hết)
STRIPS = {
    "tap-chay": ("animated_tapis_roulant", 32, None),
    "ma-tv": ("animated_old_tv", 32, None),
    "ma-sach": ("animated_spell_book", 32, None),
    "ma-guong": ("animated_haunted_mirror", 16, None),
}
# ô (cột, hàng) trong bảng cảm xúc 10x10 ô, mỗi loại 2 khung liền nhau
EMO = [("tim", 4, 2), ("cham-than", 0, 4), ("hoi", 2, 6), ("ngu", 6, 5), ("not", 6, 6), ("not2", 6, 7), ("sang", 4, 6), ("mat-troi", 2, 8), ("trang", 6, 8), ("cham", 2, 9),
       ("giot", 6, 9), ("gian", 0, 9), ("tien", 2, 4), ("nguong", 4, 9)]


def frames(name, w):
    im = Image.open(AN / (name + ".png")).convert("RGBA")
    return [im.crop((x, 0, x + w, im.height)) for x in range(0, im.width, w)]


def match(st, fr):
    """chỗ đặt hình đứng yên trong khung sao cho giống nhất"""
    best = None
    sp, fp = st.load(), fr.load()
    for dy in range(-6, fr.height - st.height + 7):
        for dx in range(-6, fr.width - st.width + 7):
            bad = 0
            for y in range(st.height):
                for x in range(st.width):
                    X, Y = x + dx, y + dy
                    p = sp[x, y]
                    q = fp[X, Y] if 0 <= X < fr.width and 0 <= Y < fr.height else (0, 0, 0, 0)
                    if (p[3] > 128) != (q[3] > 128): bad += 3
                    elif p[3] > 128 and abs(p[0] - q[0]) + abs(p[1] - q[1]) + abs(p[2] - q[2]) > 60: bad += 1
            if best is None or bad < best[0]: best = (bad, dx, dy)
    return best


def glass(st, fr):
    """gương trong game khung vàng, hình động khung nâu: giữ khung vàng, chỉ lấy phần mặt kính"""
    o = st.copy(); a, b = o.load(), fr.load(); w, h = st.size
    gold = lambda p: p[3] < 128 or p[0] > 190 and p[2] < 120 or p[0] + p[1] + p[2] < 230 and p[2] < 90 or p[0] > p[2] + 60
    for y in range(h):
        xs = [x for x in range(w) if a[x, y][3] > 128]
        if not xs: continue
        # từ hai mép đi vào, qua hết viền và khung vàng thì tới kính
        l = xs[0]
        while l <= xs[-1] and (gold(a[l, y]) or l < xs[0] + 2): l += 1
        r = xs[-1]
        while r >= l and (gold(a[r, y]) or r > xs[-1] - 2): r -= 1
        for x in range(l, r + 1):
            if x < fr.width and y < fr.height and b[x, y][3] > 128: a[x, y] = b[x, y]
    return o


def main():
    (OUT / "anim/toy").mkdir(parents=True, exist_ok=True)
    rows = []
    for key, (name, w, use) in STRIPS.items():
        base = key[:-2] if key.endswith("-r") else key
        st = Image.open(OUT / f"props/room2-{base}.png").convert("RGBA")
        fr = frames(name, w)
        if use: fr = [fr[i] for i in use]
        bad, dx, dy = match(st, fr[0])
        # khung chung: đối xứng quanh tâm hình đứng yên, cùng đáy, rộng cùng chẵn lẻ
        l = min((f.getbbox()[0] for f in fr if f.getbbox())); r = max(f.getbbox()[2] for f in fr if f.getbbox())
        t = min(f.getbbox()[1] for f in fr if f.getbbox()); b = max(f.getbbox()[3] for f in fr if f.getbbox())
        ext = max(dx - l, r - (dx + st.width), 0)
        x0, x1 = dx - ext, dx + st.width + ext
        y1 = dy + st.height
        y0 = min(t, dy)
        cells = []
        for f in fr:
            c = Image.new("RGBA", (x1 - x0, y1 - y0)); c.alpha_composite(f.crop((max(0, x0), max(0, y0), min(f.width, x1), min(f.height, y1))), (max(0, -x0), max(0, -y0))); cells.append(c)
        if key == "ma-guong": cells = [glass(st, c) for c in cells]
        s = Image.new("RGBA", (cells[0].width * len(cells), cells[0].height))
        for i, c in enumerate(cells): s.paste(c, (i * cells[0].width, 0))
        s.save(OUT / f"anim/toy/{key}.png")
        print(key, "khác", bad, "điểm, đặt", dx, dy, "khung", cells[0].size, "x", len(cells), "đáy thừa", b - y1)
        rows.append((key, st, cells))
    sh = Image.open(UI).convert("RGBA")
    emo = Image.new("RGBA", (16 * len(EMO) * 2, 16))
    for i, (n, cx, cy) in enumerate(EMO):
        for k in range(2): emo.paste(sh.crop(((cx + k) * 16, cy * 16, (cx + k) * 16 + 16, cy * 16 + 16)), ((i * 2 + k) * 16, 0))
    emo.save(OUT / "props/emo21.png")
    # bướm: 6 màu x (4 khung bay + 4 khung đậu), 16x16
    bu = Image.new("RGBA", (128, 96))
    for i in range(6):
        n = "animated_butterfly" + ("" if i == 0 else f"_{i + 1}")
        idle = AN / (n + "_idle.png")
        bu.paste(Image.open(AN / (n + ".png")).convert("RGBA"), (0, i * 16)); bu.paste(Image.open(idle).convert("RGBA"), (64, i * 16))
    bu.save(OUT / "props/buom21.png")
    Z = 3
    F = ImageFont.truetype("arial.ttf", 12)
    H = sum(max(c[0].height, st.height) * Z + 20 for _, st, c in rows) + 80
    pg = Image.new("RGB", (1500, H), (150, 140, 128)); dr = ImageDraw.Draw(pg); y = 2
    for key, st, cells in rows:
        dr.text((4, y), key, font=F, fill=(20, 10, 10)); y += 14
        h = max(cells[0].height, st.height); x = 4
        for im in [st] + cells[:14]:
            a = im.resize((im.width * Z, im.height * Z), Image.NEAREST); pg.paste(a, (x, y + (h - im.height) * Z), a); x += im.width * Z + 6
        y += h * Z + 6
    a = emo.resize((emo.width * Z, 16 * Z), Image.NEAREST); pg.paste(a, (4, y), a)
    pg.save(XEM / "toys.png"); print(pg.size)


main()
