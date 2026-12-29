"""Bản 2.1.1: dáng người ngồi có chân, nằm, chèo đò; bàn cờ tướng với ghế đẩu. Tất cả cắt, ghép từ LimeZu (bắt buộc credit).

1. anim/<loại>-sit-side/f0..5   ngồi nhìn ngang (hướng phải, game tự lật): hàng "sit" của LimeZu, chân duỗi ra trước
2. anim/<loại>-sit-down/f0..5   ngồi nhìn thẳng: LimeZu không có dáng này, nên lấy hình đứng rồi chèn 2 hàng ống chân (hàng giày đổi sang màu quần) cho chân thòng xuống
3. anim/shipper-lie/f0..1       nằm ngửa, đầu bên trái, mở mắt / nhắm mắt: xoay hình nhìn thẳng 90 độ như LimeZu làm với người nằm cáng (Hospital_Stretcher_Character)
4. anim/<loại>-row/f0..5        đứng chèo đò: hàng "push cart" của LimeZu; props/mai-cheo.png 6 khung mái chèo cắt từ ghe đánh cá (Fishing_Boat_2)
6. anim/shipper-ngu<0|1|2>/f0..5  ngủ trên chiếu / nệm / giường gỗ: đầu là hàng "sleep" của LimeZu, mền đắp là mền có người nằm trong bộ Bedroom (chiếu dùng mền một người, giường dùng mền đôi gồ bên trái). Khung cùng đáy với cái giường, chừa thêm 8 điểm phía trên cho cái đầu
5. props/co-tuong.png, props/ghe-dau.png   bàn gỗ, ô kẻ của cửa lùa Nhật làm mặt bàn cờ, quân cờ là chấm 2x2; ghế đẩu tròn
Chạy:  python -X utf8 art/src/make_dang_v22.py   rồi  python -X utf8 art/work/v21/sync.py
"""
from collections import Counter
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC, OUT = ROOT / "art/src", ROOT / "art/final"
MI = Path("F:/moderninteriors-win/1_Interiors/16x16")
AN = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/Animated_16x16/Animated_sheets_16x16")
VIEN = {(58, 58, 80), (70, 70, 94), (70, 70, 96)}          # màu viền của LimeZu
SIT, PUSH = 4, 8


def nap(file, moc):
    """nạp phần hàm của một script cũ (trước dòng `moc`), không chạy phần ghi file"""
    s = (SRC / file).read_text(encoding="utf-8"); assert moc in s, (file, moc)
    g = {"__file__": str(SRC / file), "__name__": "nap"}; exec(compile(s.split(moc)[0], file, "exec"), g); return g


def ghi(d, frames):
    d = OUT / "anim" / d; d.mkdir(parents=True, exist_ok=True)
    for i, f in enumerate(frames):
        f.save(d / f"f{i}.png")


# ---------------- ngồi nhìn thẳng
def ngoi_truoc(im, ong=2):
    w, h = im.size; b = im.getbbox()[3]; px = im.load(); r = Image.new("RGBA", (w, h + ong))
    r.paste(im.crop((0, 0, w, b - 2)), (0, 0)); r.paste(im.crop((0, b - 2, w, b)), (0, b - 2 + ong)); q = r.load()
    mau = Counter(px[x, y] for y in (b - 4, b - 3) for x in range(w) if px[x, y][3] == 255 and px[x, y][:3] not in VIEN)
    quan = mau.most_common(1)[0][0] if mau else (58, 58, 80, 255)
    for x in range(w):
        if px[x, b - 2][3] == 0:
            continue
        ria = x == 0 or px[x - 1, b - 2][3] == 0 or x == w - 1 or px[x + 1, b - 2][3] == 0 or px[x, b - 2][:3] in VIEN
        for k in range(ong):
            q[x, b - 2 + k] = (58, 58, 80, 255) if ria else quan
    return r


def bo_truoc():
    n = 0
    for d in sorted((OUT / "anim").glob("*-idle-down")):
        kind = d.name[:-len("-idle-down")]
        if not (kind == "shipper" or kind.startswith("ped-")) or "ghost" in kind or "masheet" in kind:
            continue
        ghi(kind + "-sit-down", [ngoi_truoc(Image.open(d / f"f{i}.png").convert("RGBA")) for i in range(6)]); n += 1
    return n


# ---------------- ngồi nhìn ngang
def cat_chung(frames):
    """cắt chung một khung, đáy = chân, giữ tâm ngang"""
    bs = [f.getbbox() for f in frames]; c = frames[0].width // 2; top, bot = min(b[1] for b in bs), max(b[3] for b in bs); nua = max(max(c - b[0], b[2] - c) for b in bs)
    return [f.crop((c - nua, top, c + nua, bot)) for f in frames]


SH = nap("make_shipper_limezu.py", "\nfor d, n in ((D, \"down\")")
NPC = nap("make_npcs_limezu.py", "\nfor kind, (b, e, o, h, acc, deco) in PEDS.items()")


def bo_ngang():
    n = 0
    for p in sorted((OUT / "anim/gs").glob("*.png")):          # khách ghé phòng: hàng 0 là dáng ngồi (make_guests_v20.py)
        s = Image.open(p).convert("RGBA"); ghi(f"ped-{p.stem}-sit-side", cat_chung([s.crop((i * 16, 0, i * 16 + 16, 32)) for i in range(6)])); n += 1
    ghi("shipper-sit-side", cat_chung([SH["recolor"](SH["raw"](SIT, i)) for i in range(6)]))
    for kind in ("nonla", "vendor"):
        b, e, o, h, acc, deco = NPC["PEDS"][kind]; sh = NPC["sheet"](b, e, o, h, acc); fr = [NPC["frame"](sh, SIT, i) for i in range(6)]
        for f in fr:
            NPC["non_la"](f, NPC["head"](f), None, NPC["R"])
        ghi(f"ped-{kind}-sit-side", cat_chung(fr))
    return n + 3


def ngoi_ngang_be(im):
    """bộ con nít của LimeZu không có dáng ngồi: giữ thân đứng nhìn ngang, thay ba hàng chân bằng khúc chân duỗi vẽ y theo hàng "sit" của người lớn"""
    q = im.copy(); px = q.load(); b = im.getbbox()[3]; V = (58, 58, 80, 255); quan, giay = px[9, b - 3], px[6, b - 2]
    for y in range(b - 2, b):
        for x in range(im.width):
            px[x, y] = (0, 0, 0, 0)
    for dy, o in ((5, {12: V, 13: V}), (4, {12: V, 13: giay, 14: V}), (3, {11: V, 12: quan, 13: giay, 14: V}), (2, {5: V, **{x: quan for x in range(6, 13)}, 13: giay, 14: V}), (1, {x: V for x in range(6, 14)})):
        for x, c in o.items():
            px[x, b - dy] = c
    return q


def bo_be():
    for kind in ("ped-be", "ped-nhoc", "ped-tit", "ped-bena"):
        ghi(kind + "-sit-side", [ngoi_ngang_be(Image.open(OUT / f"anim/{kind}-idle-side/f{i}.png").convert("RGBA")) for i in range(6)])


# ---------------- nằm ngửa
def nam():
    f = Image.open(OUT / "anim/shipper-idle-down/f0.png").convert("RGBA"); ngu = SH["recolor"](SH["raw"](3, 0)); b = ngu.getbbox(); ngu = ngu.crop(b); n = f.copy()
    best = min(((sum(1 for y in range(ngu.height) for x in range(ngu.width) if 0 <= x + dx < f.width and 0 <= y + dy < f.height and ngu.getpixel((x, y))[3] and ngu.getpixel((x, y)) != f.getpixel((x + dx, y + dy)))), dx, dy) for dx in range(-3, 4) for dy in range(-2, 4))
    k, dx, dy = best
    for y in range(ngu.height - 6, ngu.height):                # chỉ lấy hàng mắt, má
        for x in range(2, ngu.width - 2):
            p = ngu.getpixel((x, y))
            if p[3] and 0 <= x + dx < f.width and 0 <= y + dy < 13:
                n.putpixel((x + dx, y + dy), p)
    ghi("shipper-lie", [ngoi_truoc(q, 3).transpose(Image.ROTATE_90) for q in (f, n)]); return best


# ---------------- ngủ trên giường
def ngu_giuong():
    BD = MI / "Theme_Sorter_Shadowless_Singles/4_Bedroom_Singles_Shadowless"; P = OUT / "props"

    def men(k):
        im = Image.open(next(BD.glob(f"*_{k}.png"))).convert("RGBA"); return im.crop(im.getbbox())
    nem = Image.open(P / "room2-nem.png").convert("RGBA"); W, T = 32, 8
    #        cỡ chỗ nằm, giữa đầu, đáy cằm, mền, chỗ đặt mền
    for lv, (h, cx, cam, m, mx, my) in enumerate(((32, 16, 12, men(197), 8, 11), (25, 16, 12, nem.crop((0, 11, 32, 25)), 0, 11), (38, 8, 17, men(286).crop((0, 0, 32, 14)), 0, 16))):
        fr = []
        for k in range(6):
            f = SH["recolor"](SH["raw"](3, k)); nh = 1 if k in (2, 3) else 0; f = f.crop(f.getbbox()); q = Image.new("RGBA", (W, h + T))
            q.alpha_composite(f, (cx - f.width // 2, T + cam - f.height - nh)); q.alpha_composite(m, (mx, T + my)); fr.append(q)
        ghi(f"shipper-ngu{lv}", fr)


# ---------------- chèo đò
BUOC = [(2, 0), (0, 1), (3, 2), (3, 2), (0, 1), (2, 0)]       # (khung push cart, người nhích tới mấy điểm)


def cheo_nguoi():
    def bo(lay, ten):
        fr = []
        for k, dx in BUOC:
            f = lay(k); q = Image.new("RGBA", (f.width + 8, f.height)); q.alpha_composite(f, (4 + dx, 0)); fr.append(q)
        ghi(ten, cat_chung(fr))
    bo(lambda k: SH["recolor"](SH["raw"](PUSH, k)), "shipper-row")
    sh = NPC["sheet"](7, 1, "25_04", "15_04")                  # áo màu mận cho khỏi chìm vô màu ghe

    def non(k):
        f = NPC["frame"](sh, PUSH, k); NPC["non_la"](f, NPC["head"](f), None, NPC["R"]); return f
    bo(non, "co-do-row")


GO = [(58, 58, 80), (107, 80, 82), (179, 94, 63), (181, 117, 77), (202, 136, 84), (217, 161, 106), (145, 102, 98), (107, 80, 82), (58, 58, 80)]


def mai_cheo():
    """mái chèo của ghe đánh cá: mỗi hàng là một nhịp 9 điểm lệch 3-4 điểm; lật ngang cho mái nằm phía sau lái"""
    im = Image.open(AN / "Fishing_Boat_2_right_16x16.png").convert("RGBA"); fr = []
    dau = [43, 44, 47, 50, 53, 56, 59, 62, 65, 68, 71]        # cột đầu của nhịp ở hàng 42..52 trong tờ gốc
    for t in range(6):
        q = Image.new("RGBA", (52, 22)); s = im.crop((t * 96, 0, t * 96 + 96, 64))
        for j, x0 in enumerate(dau):
            for i, c in enumerate(GO):
                x = x0 + i - 42
                if j == 0 and i > 6 or not 0 <= x < 52:
                    continue
                q.putpixel((x, j + 1), c + (255,))
        for y in range(50, 60):                               # lưỡi chèo chìm trong nước; nhịp đẩy (khung 1-3) thì có thêm bọt sáng
            for x in range(76, 90):
                p = s.getpixel((x, y))
                if p[3] and p[2] > p[0] + 40 and (t in (1, 2, 3) or p[1] < 160) and x - 42 < 52 and y - 41 < 22 and q.getpixel((x - 42, y - 41))[3] == 0:
                    q.putpixel((x - 42, y - 41), p)
        fr.append(q.transpose(Image.FLIP_LEFT_RIGHT))
    w, h = fr[0].size; st = Image.new("RGBA", (w * 6, h))
    for i, f in enumerate(fr):
        st.alpha_composite(f, (i * w, 0))
    st.save(OUT / "props/mai-cheo.png"); return st.size


def chieu():
    """chiếu sân thượng: gối dời qua bên trái để nằm ngang"""
    im = Image.open(OUT / "props/chieu21.png").convert("RGBA"); goi = im.crop((9, 3, 23, 11)); im.paste(im.crop((0, 13, 31, 22)), (0, 3)); im.paste(im.crop((0, 13, 31, 14)), (0, 2))
    g = goi.transpose(Image.ROTATE_90); im.alpha_composite(g, (2, 9)); im.save(OUT / "props/chieu-ngang.png"); return im.size


# ---------------- bàn cờ
def bo_bong(q):
    q = q.copy(); px = q.load()
    for y in range(q.height):
        for x in range(q.width):
            p = px[x, y]
            if p[3] and abs(p[0] - 167) < 12 and abs(p[1] - 150) < 12 and abs(p[2] - 150) < 12:
                px[x, y] = (0, 0, 0, 0)
    return q.crop(q.getbbox())


def ban_co():
    g = Image.open(MI / "Theme_Sorter/1_Generic_16x16.png").convert("RGBA"); ban = bo_bong(g.crop((221, 561, 243, 583))); ghe = bo_bong(g.crop((0, 283, 15, 298)))
    for p in (MI / "Theme_Sorter_Shadowless_Singles/20_Japanese_Interiors_Singles_Shadowless").glob("*_61.png"):
        l = Image.open(p).convert("RGBA"); l = l.crop(l.getbbox()).crop((1, 8, 14, 19))
    px = l.load(); do, den = (171, 44, 52, 255), (58, 58, 80, 255)
    for x, y, c in ((1, 1, den), (5, 2, den), (9, 1, den), (6, 4, den), (2, 6, do), (6, 8, do), (10, 6, do), (10, 9, do)):
        for i in range(2):
            for j in range(2):
                px[x + i, y + j] = c
    ban.alpha_composite(l, ((ban.width - l.width) // 2, 2)); ban.save(OUT / "props/co-tuong.png"); ghe.save(OUT / "props/ghe-dau.png"); return ban.size, ghe.size


if __name__ == "__main__":
    bo_be(); print("ngồi thẳng", bo_truoc(), "loại; ngồi ngang", bo_ngang(), "loại; nằm", nam()); ngu_giuong(); cheo_nguoi(); print("chiếu", chieu(), "mái chèo", mai_cheo(), "bàn cờ, ghế", ban_co())
