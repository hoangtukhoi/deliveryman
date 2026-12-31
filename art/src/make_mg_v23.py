"""Bản 2.1.1: ba trò lễ mới ở công viên mấy khu phố (bản giờ thật): ném vòng (MgVong.cs), lô tô (MgLoto.cs), đập niêu (MgNieu.cs), với bốn quầy ngoài phố fest/fair-*.png.
Ghép từ LimeZu Modern Interiors / Exteriors (bắt buộc credit), dùng chung bộ hàm của make_mg_v22.py. Nền 1x, game phóng 2 lần, mỗi cảnh có bản ngày với bản đêm.
Chạy:  python -X utf8 art/src/make_mg_v23.py [vong|loto|nieu|quay...]   rồi  python -X utf8 art/work/v21/sync.py"""
import random
import sys

from PIL import Image

import make_le_v22 as LE
import make_mg_v22 as M
import make_nha_v22 as N
import map21
from make_mg_v22 import INK, ROOT, TOI, cham, co, dai_nguoi, dan, dem, den_sang, hinh, khung_san_khau, luu, quay_keo

FEST = ROOT / "art/final/fest"
MG = {}
W, H = 320, 180
P, V, B, C, S = "e:tp:", "e:vu:", "e:bi:21_Beach_16x16_", "e:tr:", "e:sc:"


def mg(f):
    MG[f.__name__] = f; return f


def lat(im, o, x0, y0, x1, y1):
    """lát một bộ 2x2 ô 16x16"""
    for y in range(y0, y1, 16):
        for x in range(x0, x1, 16):
            im.paste(o[(x // 16) % 2 + (y // 16) % 2 * 2], (x, y))


def doi(im, bang):
    """đổi màu đúng từng điểm: {(r, g, b): (r, g, b)}"""
    o = im.copy(); p = o.load()
    for y in range(o.height):
        for x in range(o.width):
            q = p[x, y]
            if q[3] and q[:3] in bang:
                p[x, y] = bang[q[:3]] + (q[3],)
    return o


# ---------------- ném vòng ----------------
VONG = ["...kkkkkkk...", ".kkaaaaaaakk.", "kaabbkkkbbaak", "kabk.....kbak", "kbbkk...kkbbk", ".kkbbbbbbbkk.", "...kkkkkkk..."]
MAU_VONG = [("f75d51", "b91b29"), ("ffd24a", "d8862a"), ("5aa8f0", "2a5fa8"), ("8fd35a", "3f8a4a"), ("f58ac0", "b83f82")]


@mg
def vong():
    """Ném vòng ở công viên Bến Mới: ba dãy bàn bày chai xếp bậc, chú giữ trò đứng bên trái, bà con đứng coi hai bên. Sau lưng là bờ sông có rào.
    vg-nen, vg-nen-dem; chai vg-chai0..3; vòng vg-vong0..4 (cả vòng), vg-vong-s0..4 (nửa sau, vẽ trước cái chai), vg-vong-t0..4 (nửa trước)"""
    im = Image.new("RGBA", (W, H), TOI); co(im); R = random.Random(5)
    # bờ sông: nước, bờ kè lát đá, rào sắt
    nuoc = map21.SEA_FULL if hasattr(map21, "SEA_FULL") else None
    for y in range(0, 32, 16):
        for x in range(0, W, 16):
            im.paste(nuoc[(x // 16) % 2 + (y // 16) % 2 * 2], (x, y))
    lat(im, map21.STONE, 0, 32, W, 48); d = im.load()
    for x in range(W):
        d[x, 31] = INK; d[x, 32] = (206, 200, 196, 255); d[x, 47] = (92, 84, 92, 255)
    rao = map21.rao_ngang("sat", W // 16)
    im.alpha_composite(rao.crop((0, 0, W, rao.height)), (0, 44 - rao.height))
    for x, y, k in ((20, 74, 1), (66, 68, 3), (258, 68, 3), (302, 74, 1)):
        dan(im, f"{P}Tree_{k}", x, y)
    for x, y, k in ((42, 78, "Bush_18"), (96, 60, "Bush_5"), (228, 60, "Bush_5"), (282, 78, "Bush_20")):
        dan(im, V + k, x, y)
    for x in (124, 160, 196):
        dan(im, f"{P}Flower_Bush_{1 + (x // 36) % 2}", x, 57)
    # sân lát đá
    lat(im, map21.STONE, 0, 88, W, H)
    for x in range(W):
        d[x, 87] = (92, 84, 92, 255); d[x, 88] = tuple(int(v * .8) for v in d[x, 88][:3]) + (255,)
    for x in (10, 310):
        dan(im, P + "Street_Lamp_5", x, 128, True)
    dan(im, P + "Candies_Cart_2", 286, 122, True); dan(im, C + "Pier_Crates_3", 32, 112, True); dan(im, "by:22", 24, 100); dan(im, "by:24", 40, 99)
    # ba dãy bàn: mặt ván, viền khăn sọc
    _, q = quay_keo("fair-can", 172); q = q.crop((0, q.height - 13, 172, q.height)); mau = [None, {(0x3f, 0x78, 0xc8): (0xd2, 0x3c, 0x3c), (0x2a, 0x4f, 0x8a): (0x8e, 0x22, 0x2e)}, {(0x3f, 0x78, 0xc8): (0x2a, 0x9d, 0x8f), (0x2a, 0x4f, 0x8a): (0x1b, 0x6a, 0x64)}]
    van = hinh("e:gs:Table_1"); mat = van.crop((3, 2, 39, 14))
    for i, y in enumerate((58, 78, 98)):                    # mặt bàn từ y, sâu 13, khăn rủ 12
        ban = Image.new("RGBA", (172, 26))
        for x in range(1, 171):
            ban.paste(mat.crop(((x - 1) % 36, 0, (x - 1) % 36 + 1, 12)), (x, 1))
        for x in range(172):
            ban.putpixel((x, 0), INK)
        for y2 in range(13):
            ban.putpixel((0, y2), INK); ban.putpixel((171, y2), INK)
        kh = doi(q, mau[i]) if mau[i] else q; ban.alpha_composite(kh, (0, 13))
        dan(im, ban, 160, y + 26, True)
    goc = im.copy()
    for ten, a in (("vg-nen", goc), ("vg-nen-dem", dem(goc, [(160, 90, 130, 1.0, (1.04, .97, .86)), (10, 90, 40, .85, (1.05, .98, .84)), (310, 90, 40, .85, (1.05, .98, .84)), (286, 104, 46, .9, (1.05, .95, .84)), (60, 160, 100, .85, (1.0, .92, .84)), (260, 160, 100, .85, (1.0, .92, .84)), (160, 168, 80, .85, (1.0, .92, .84))]))):
        if ten.endswith("dem"):
            den_sang(a, 128, 10, 310)
        luu(a, ten)
    for i in range(4):
        luu(hinh(f"{B}Ship_Bar_Bottle_{i + 1}_Table"), f"vg-chai{i}")
    for i, (a, b) in enumerate(MAU_VONG):
        v = cham(VONG, {"k": "28264c", "a": a, "b": b}); luu(v, f"vg-vong{i}")
        s, t = v.copy(), v.copy()
        for y in range(7):
            for x in range(13):
                (t if y < 4 else s).putpixel((x, y), (0, 0, 0, 0))
        luu(s, f"vg-vong-s{i}"); luu(t, f"vg-vong-t{i}")
    xem = goc.copy()
    for r, (y, n, dx) in enumerate(((66, 5, 30), (86, 6, 26), (106, 5, 30))):
        for i in range(n):
            dan(xem, hinh(f"{B}Ship_Bar_Bottle_{(i + r) % 4 + 1}_Table"), 160 + (i - (n - 1) / 2) * dx, y)
    return xem


def man(w, cao, bang=((112, 22, 40), (156, 32, 48), (196, 48, 56), (224, 84, 72))):
    """màn sân khấu: kéo dài tấm màn phòng thử đồ LimeZu, đổi sang đỏ theo độ sáng"""
    t = Image.open(M.N.MI.parents[1] / "3_Animated_objects/16x16/spritesheets/animated_fitting_room_curtain.png").convert("RGBA").crop((0, 6, 32, 31)); o = Image.new("RGBA", (w, cao)); n = t.height
    for x in range(w):
        for y in range(cao):
            q = t.getpixel((x % 32, y if y < 8 else n - (cao - y) if y >= cao - 6 else 8 + (y - 8) % 8))
            if q[3]:
                l = sum(q[:3]) / 3; o.putpixel((x, y), q if l < 82 or q[0] > q[2] + 30 else bang[0 if l < 118 else 1 if l < 146 else 2 if l < 172 else 3] + (255,))
    return o


# ---------------- lô tô ----------------
@mg
def loto():
    """Gánh lô tô ở công viên Xóm Hẻm Rối: sân khấu nhỏ có giàn đèn, hai thùng loa, chị hô số đứng giữa bên rổ cầu. Bà con đứng dưới coi (game vẽ), tờ lô tô của mình nằm đè nửa dưới màn.
    lt-nen, lt-nen-dem; lt-ro (rổ cầu trên bàn); lt-mic; lt-cau (trái cầu gỗ, chữ số game ghi); lt-hot0..2 (hột me)"""
    im = Image.new("RGBA", (W, H), TOI); co(im)
    nha = lambda ten, x, day: im.alpha_composite((h := hinh("f:buildings/" + ten)).crop((0, max(0, h.height - day), h.width, h.height)), (x, max(0, day - h.height)))
    for ten, x in (("m2-q-com", 0), ("m2-q-tea", 240)):
        nha(ten, x, 74)
    lat(im, map21.STONE, 0, 76, W, H); d = im.load()
    for x in range(W):
        d[x, 75] = (92, 84, 92, 255); d[x, 76] = tuple(int(v * .8) for v in d[x, 76][:3]) + (255,)
    st = hinh(B + "Example_Big_Stage_1"); st = st.crop((0, 0, 177, st.height)); cao = 56                         # sân khấu gỗ, rút bớt chiều sâu
    o = Image.new("RGBA", (177, cao)); o.paste(st.crop((0, 0, 177, cao - 16)), (0, 0)); o.paste(st.crop((0, st.height - 16, 177, st.height)), (0, cao - 16)); dan(im, o, 160, 114, True)
    m = man(146, 44); im.alpha_composite(m, (87, 22)); d = im.load()
    for x in range(80, 240):                                 # bóng chân màn đổ xuống sàn
        for y in range(66, 70):
            d[x, y] = tuple(int(v * (.7 + .07 * (y - 66))) for v in d[x, y][:3]) + (255,)
    dan(im, khung_san_khau("Big", 92), 160, 98)
    for x in (98, 222):
        dan(im, B + "Medium_Loudspeaker", x, 98)
    for x in (62, 258):
        dan(im, "ms:43", x, 124, True)
    for x in (16, 304):
        dan(im, P + "Street_Lamp_5", x, 126, True)
    dan(im, P + "Pot_3", 40, 90, True); dan(im, P + "Pot_4", 280, 90, True)
    goc = im.copy()
    for ten, a in (("lt-nen", goc), ("lt-nen-dem", dem(goc, [(160, 76, 104, 1.0, (1.06, .98, .86)), (16, 88, 44, .85, (1.05, .98, .84)), (304, 88, 44, .85, (1.05, .98, .84)), (40, 58, 56, .8, (1.08, .94, .72)), (282, 58, 56, .8, (1.08, .94, .72)), (160, 136, 150, .8, (1.0, .92, .84))]))):
        if ten.endswith("dem"):
            den_sang(a, 126, 16, 304)
        luu(a, ten)
    ban = hinh("e:gs:Table_1").resize((42, 24), 0); g = hinh(C + "Basket_1"); r = Image.new("RGBA", (42, 34)); r.alpha_composite(ban, (0, 10)); r.alpha_composite(g, (13, 6))
    cau = cham([".kkk.", "kwwbk", "kwbbk", ".kkk."], {"k": "28264c", "w": "fddcb1", "b": "e99a4b"})
    for x, y in ((15, 4), (20, 3), (24, 5), (18, 6), (22, 7)):
        r.alpha_composite(cau, (x, y))
    luu(r, "lt-ro"); luu(hinh("ms:62"), "lt-mic")
    luu(cham(["....kkkkkkkkk....", "..kkwwwwwwwwwkk..", ".kwwwwwwwwwwwwbk.", ".kwwwwwwwwwwwwbk.", "kwwwwwwwwwwwwwbbk", "kwwwwwwwwwwwwwbbk", "kwwwwwwwwwwwwwbbk", "kwwwwwwwwwwwwwbbk", "kwwwwwwwwwwwwwbbk", "kwwwwwwwwwwwwwbbk", "kwwwwwwwwwwwwbbbk", "kbwwwwwwwwwwwbbok", ".kbwwwwwwwwwbbok.", ".kbbwwwwwwbbbbok.", "..kkbbbbbbbbbkk..", "....kkkkkkkkk...."],
                  {"k": "28264c", "w": "ffe9c4", "b": "f0bd78", "o": "d8924a"}), "lt-cau")
    for i, h in enumerate((["..kkkk..", ".kmmdnk.", "kmhmddnk", "kmmddnnk", ".knnnnk.", "..kkkk.."], [".kkkkk.", "kmmmdnk", "kmhddnk", "kmmdnnk", "knnnnk.", ".kkkk.."], ["..kkkk.", ".kmmddk", "kmhmdnk", "kmddnnk", ".knnnk.", "..kkk.."])):
        luu(cham(h, {"k": "28181c", "m": "8a4a32", "h": "d08a5a", "d": "6a3226", "n": "4a201c"}), f"lt-hot{i}")
    xem = goc.copy(); dan(xem, r, 126, 104); dan(xem, hinh("ms:62"), 174, 104); return xem


# ---------------- đập niêu ----------------
NIEU = [".....kkkkkk.....", "....kcccccck....", "...kaaaaaaabk...", "....kkkkkkkk....", "..kkaaaaabbbkk..", ".kaaaaaaabbbbbk.", "kahhaaaaabbbbbck", "kahhaaaaabbbbbck", "kaaaaaaaabbbbbck", "kaaaaaaaabbbbcck", ".kaaaaaabbbbcck.", ".kkaaaabbbbcckk.", "...kkbbbbcckk...", ".....kkkkkk....."]
MANH = [["..kk..", ".kabk.", "kaabbk", ".kkkk."], [".kkk.", "kabbk", "kabk.", ".kk.."], [".kk.", "kabk", "kbbk", ".kk."]]
SET = {"k": "3a1f26", "a": "c9764a", "b": "a4553a", "c": "7c3a30", "h": "e8a878"}


@mg
def nieu():
    """Bịt mắt đập niêu ở bãi Biển Hạnh Phúc: giàn tre treo năm cái niêu giữa bãi cát, sau lưng là biển, dừa với dù hai bên. Bà con đứng hai đầu chỉ đường (game vẽ).
    nd-nen, nd-nen-dem; nd-gian (giàn tre, vẽ sau người đứng trong); nd-nieu; nd-manh0..2; nd-keo0..3; nd-gay (khúc tre cầm tay)"""
    im = Image.new("RGBA", (W, H), TOI); R = random.Random(9); T, d = map21.SEA_FULL, None
    for y in range(0, 48, 16):
        for x in range(0, W, 16):
            im.paste(T[(x // 16) % 2 + (y // 16) % 2 * 2], (x, y))
    cat = map21.CAT_DAC
    for y in range(48, H, 16):
        for x in range(0, W, 16):
            im.paste(cat, (x, y))
    mep = map21.SEA[2]["S"]
    for x in range(0, W, 16):
        im.paste(mep, (x, 48))
    dan(im, B + "Palm_Tree", 78, 74, True); dan(im, B + "Palm_Tree", 236, 74, True); dan(im, B + "Bamboo_Bar_Counter_2_Sand", 288, 96, True)
    dan(im, B + "Bamboo_Bar_Chiar_1_Sand", 274, 108, True); dan(im, B + "Bamboo_Bar_Chiar_1_Sand", 302, 108, True)
    dan(im, B + "Yellow_Beach_Umbrella_Opened", 28, 102, True); dan(im, B + "Multicolor_Beach_Towel_1", 48, 104, True)
    for h in ("White_Shell_1_Vers_1", "Pink_Shell_2_Vers_1", "Yellow_Small_Starfish", "Blue_Small_Starfish", "Gold_Shell_1_Vers_1", "White_Shell_3", "Purple_Small_Starfish"):
        dan(im, B + h, R.randrange(20, 300), R.randrange(128, 176))
    dan(im, B + "Sand_Castle_2_Vers_1", 34, 168, True); dan(im, B + "Ball", 290, 160, True)
    goc = im.copy()
    for ten, a in (("nd-nen", goc), ("nd-nen-dem", dem(goc, [(160, 104, 130, 1.0, (1.04, .97, .86)), (160, 70, 60, .9, (1.08, .94, .72)), (40, 150, 90, .85, (1.0, .92, .84)), (280, 150, 90, .85, (1.0, .92, .84)), (160, 170, 110, .85, (1.0, .92, .84))]))):
        luu(a, ten)
    # giàn tre: hai cột, một xà ngang, cắt từ quầy tre LimeZu
    q = hinh(B + "Bamboo_Bar_Counter_1"); xa = q.crop((1, 6, 46, 11)); g = Image.new("RGBA", (228, 96)); cot = xa.crop((0, 0, 44, 5)).rotate(90, expand=True)      # khúc tre có mắt, nằm ngang; quay đứng làm cột
    for x in (8, 214):
        for y in range(2, 96):
            for i in range(5):
                g.putpixel((x + 1 + i, y), cot.getpixel((i, y % 44)))
            g.putpixel((x, y), INK); g.putpixel((x + 6, y), INK)
    for x in range(228):
        for y in range(5):
            g.putpixel((x, y + 5), xa.getpixel((x % 44, y)) if 0 < x < 227 else INK)
        g.putpixel((x, 4), INK); g.putpixel((x, 10), INK)
    for x in (8, 214):                                       # dây buộc chỗ hai cây tre gác lên nhau
        for y in range(3, 12):
            for i in range(-1, 8):
                g.putpixel((x + i, y), INK if y in (3, 11) or i in (-1, 7) else ((206, 150, 96) if (y + i) % 3 else (146, 92, 66)) + (255,))
    cot = cot.crop((0, 0, 5, 24))
    luu(g, "nd-gian")
    n = cham(NIEU, SET); luu(n, "nd-nieu")
    for i, h in enumerate(MANH):
        luu(cham(h, SET), f"nd-manh{i}")
    for i, (a, b) in enumerate((("f75d51", "ffd24a"), ("5aa8f0", "ffffff"), ("8fd35a", "ffffff"), ("f58ac0", "ffd24a"))):
        luu(cham(["k.kk.k", "kkaakk", "kkbakk", "k.kk.k"], {"k": "28264c", "a": a, "b": b}), f"nd-keo{i}")
    g2 = Image.new("RGBA", (5, 26))
    for y in range(26):
        for i in range(5):
            g2.putpixel((i, y), (0, 0, 0, 0) if y in (0, 25) and i in (0, 4) else INK if y in (0, 25) or i in (0, 4) else cot.getpixel((i, y % 24)))
    luu(g2, "nd-gay")
    xem = goc.copy(); dan(xem, g, 160, 156)
    for i in range(5):
        dan(xem, n, 160 + (i - 2) * 40, 96)
    return xem


# ---------------- quầy ngoài phố ----------------
@mg
def quay():
    """bốn quầy trò chơi đứng ở công viên bốn khu phố: fest/fair-vong, fair-loto, fair-nieu, fair-ro"""
    g = LE.v13(); st, HX = g["stall"], g["H"]; ch = [hinh(f"{B}Ship_Bar_Bottle_{i + 1}_Table") for i in range(4)]; vong = [cham(VONG, {"k": "28264c", "a": a, "b": b}) for a, b in MAU_VONG]
    st(HX("f0b03a"), HX("b8742a"), g["WHT"], 46, None, [(ch[i % 4], 8 + i * 6, 35) for i in range(6)] + [(vong[0], 14, 35), (vong[2], 32, 35)]).save(FEST / "fair-vong.png")
    to = cham(["kkkkkkkkkkkkkkk", "krrrrrrrrrrrrrk", "kwwkkwwwkkwwkkk", "kwwkkwwwkkwwkkk", "kkkwwkkkwwkkwwk", "kkkwwkkkwwkkwwk", "kwwkkwwkkwwkwwk", "kwwkkwwkkwwkwwk", "kkkkkkkkkkkkkkk"], {"k": "28264c", "r": "d23c3c", "w": "fff0d8"})
    ro = hinh(C + "Basket_1")
    st(HX("d23c3c"), HX("a42830"), HX("ffd65c"), 46, None, [(to, 13, 34), (ro, 32, 37)]).save(FEST / "fair-loto.png")
    n = cham(NIEU, SET)
    st(HX("2a9d8f"), HX("1b6a64"), g["WHT"], 46, None, [(n, 13, 37), (n, 32, 37)]).save(FEST / "fair-nieu.png")
    r = hinh(S + "Basketball_Net_1"); b = hinh(S + "Basketball_Ball_1"); o = Image.new("RGBA", (46, 63)); o.alpha_composite(r, (8, 0))
    for x, y in ((0, 55), (9, 54), (37, 55)):
        o.alpha_composite(b, (x, y))
    o.save(FEST / "fair-ro.png")
    im = Image.new("RGBA", (200, 70), (83, 166, 93, 255))
    for i, k in enumerate(("vong", "loto", "nieu", "ro")):
        dan(im, Image.open(FEST / f"fair-{k}.png").convert("RGBA"), 26 + i * 49, 68)
    return im


# ---------------- bốn món quà đổi bằng vé, bày trong phòng trọ ----------------
CHAI = [["...kkk...", "...kck...", "...kck...", "..kkkkk..", "...kgk...", "...kgk...", "...kyk...", "..kgwdk..", ".khgwgdk.", "khgyggddk", "khgwggddk", "khggwwddk", "khgggyddk", "khggwgddk", "khgwggddk", "khgygwddk", "khgggwydk", "kggggwddk", ".kdddddk.", "..kkkkk.."],
        ["..kkk..", "..kck..", ".kkkkk.", "..kgk..", ".khwdk.", "khgywdk", "khgwgdk", "khywgdk", "khgwydk", "khgwgdk", "kgywgdk", "kggwydk", ".kdddk.", "..kkk.."],
        ["..kkk..", "..kck..", ".kkkkk.", ".khwdk.", "khgywdk", "khywgdk", "kggwydk", "kgywgdk", ".kdddk.", "..kkk.."]]
MAU_CHAI = [("5ab89a", "38806f", "c4f4dc"), ("5aa8e0", "3a68ac", "d0f0ff"), ("8fcf6a", "4f8f4c", "e2f8c0")]


@mg
def qua():
    """props/room2-le-chai (chai bỏ dây đèn), room2-le-to (tờ lô tô lồng khung), room2-le-nieu (niêu trồng cây), room2-le-ro (kệ banh). Món treo tường rộng tối đa 46 điểm, kẻo phòng hai cửa sổ không treo được"""
    N.BO["gy"] = "8_Gym_Singles_Shadowless"; ra = {}
    # ba cái chai, dây đèn quấn bên trong
    im = Image.new("RGBA", (23, 21))
    for i, (x, y) in ((1, (0, 6)), (0, (7, 0)), (2, (16, 11))):
        g, d, h = MAU_CHAI[i]; im.alpha_composite(cham(CHAI[i], {"k": "3a3a50", "c": "b8834f", "g": g, "d": d, "h": h, "y": "fff08a", "w": "e0b050"}), (x, y))
    ra["chai"] = im
    # khung treo tường LimeZu, bên trong là tờ lô tô mười cột ba hàng
    f = hinh("ms:108").copy(); GIAY, DO, MUC = (255, 240, 216, 255), (210, 60, 60, 255), (58, 58, 80, 255)
    for y in range(2, 14):
        for x in range(2, 25):
            f.putpixel((x, y), GIAY)
    for r, hang in enumerate(("x.x.xx.x..", ".x.xx.x.x.", ".xx..x.x.x")):  # x: ô có số, chấm: ô trống tô đỏ
        for k, o in enumerate(hang):
            for j in range(3):
                for i in range(2):
                    f.putpixel((3 + k * 2 + (k > 4) + i, 2 + r * 4 + j), DO if o == "." else MUC if j == 1 and i == 0 else GIAY)
    ra["to"] = f
    # niêu bể miệng, trồng cây
    n = cham(NIEU, SET); c = hinh("lr:15").crop((0, 0, 12, 9)); im = Image.new("RGBA", (16, 21)); im.alpha_composite(n, (0, 7)); im.alpha_composite(c, (2, 0)); im.alpha_composite(n.crop((4, 1, 12, 4)), (4, 8)); ra["nieu"] = im
    # kệ hai tầng, bốn trái banh
    k = hinh("gy:166"); b = [hinh("ms:79"), hinh("ms:245")]; im = Image.new("RGBA", (31, 28)); im.alpha_composite(k, (0, 5))
    for i, (x, y) in enumerate(((5, 2), (16, 2))):
        im.alpha_composite(b[i], (x, y))
    for i, (x, y) in enumerate(((4, 11), (15, 11))):
        im.alpha_composite(b[1 - i], (x, y))
    im.alpha_composite(k.crop((0, 8, 31, 11)), (0, 13)); im.alpha_composite(k.crop((0, 17, 31, 23)), (0, 22)); im.alpha_composite(k.crop((0, 0, 4, 23)), (0, 5)); im.alpha_composite(k.crop((27, 0, 31, 23)), (27, 5)); ra["ro"] = im
    xem = Image.new("RGBA", (130, 40), (196, 176, 150, 255)); x = 6
    for t, i in ra.items():
        i.save(ROOT / f"art/final/props/room2-le-{t}.png"); xem.alpha_composite(i, (x, 36 - i.height)); x += i.width + 8
    return xem


if __name__ == "__main__":
    for ten in sys.argv[1:] or list(MG):
        a = MG[ten](); a.convert("RGB").resize((a.width * 3, a.height * 3), 0).save(ROOT / f"art/work/v23/tam/xem-{ten}.png")
