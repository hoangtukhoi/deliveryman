"""Bản 2.1.1: hình mới cho các trò chơi phụ ở bản giờ thật (MgMoi.cs và các file Mg*.cs). Ghép toàn bộ từ LimeZu Modern Interiors / Exteriors (bắt buộc credit), không vẽ tay.
Nền 1x, game phóng 2 lần. Ra: art/final/props/mg/*.png, mg.json.  Luật chơi, toạ độ chơi nằm trong file C# của từng trò, ở đây chỉ có hình.
Chạy:  python -X utf8 art/src/make_mg_v22.py [tên trò...]   rồi  python -X utf8 art/work/v21/sync.py"""
import json
import random
import sys

import numpy as np
from PIL import Image

import make_le_v22 as LE
import make_nha_v22 as N
import map21
from make_nha_v22 import FLOORS, INK, ROOT, WALLS, cua_so, dat_len, hinh, keo, khung, lat, to_kinh

N.BO.update({"cf": "13_Conference_Hall_Singles_Shadowless", "tv": "23_Television_and_Film_Studio_Singles_Shadowless", "ic": "24_Ice_Cream_Shop_Singles_Shadowless", "sh": "25_Shooting_Range_Singles_Shadowless",
             "ho": "19_Hospital_SIngles_Shadowless", "gy": "8_Gym_Singles_Shadowless", "xm": "15_Christmas_Singles_Shadowless", "ja": "18_Jail_Singles_Shadowless", "hw": "11_Halloween_Singles_Shadowless"})
map21.THEME.update({"fs": ("18_Fire_Station_Singles_16x16", "ME_Singles_Fire_Station_16x16_"), "mk": ("9_Shopping_Center_and_Markets_Singles_16x16", "ME_Singles_Shopping_Center_and_Markets_16x16_"),
                    "ct": ("2_City_Terrains_Singles_16x16", "ME_Singles_City_Terrains_16x16_"), "po": ("15_Police_Station_Singles_16x16", "ME_Singles_Police_Station_16x16_"), "gb": ("4_Generic_Building_Singles_16x16", "ME_Singles_Generic_Building_16x16_")})
RAW = ROOT / "art/raw/mg-gemini-v22"
OUT = ROOT / "art/final/props/mg"
OUT.mkdir(parents=True, exist_ok=True)
TOI = (31, 26, 36, 255)
MG = {}


def gemini(ten, n=64):
    """tờ 2x2 Gemini vẽ đúng lưới (raw/mg-gemini-v22): chép nguyên từng điểm, không thu phóng"""
    return LE.to("../mg-gemini-v22/" + ten, n, tol=30)


def mg(f):
    MG[f.__name__] = f; return f


def luu(im, ten):
    im.save(OUT / (ten + ".png")); print("mg/" + ten, im.size)


def tuong_o(cot, hang):
    """một ô tường 16x32 của Room Builder (cột nhóm 0/1, hàng)"""
    return WALLS.crop((cot * 176 + 8, hang * 32, cot * 176 + 24, hang * 32 + 32))


def lat_tuong(im, cot, hang, x0, x1, y, cao=32, khuc=None):
    """lát tường từ x0 tới x1, đỉnh ở y. cao > 32 thì chèn thêm thân tường: tường trơn lặp một hàng, tường gạch lặp nguyên khúc (từ hàng, tới hàng)"""
    t = tuong_o(cot, hang); a, b = khuc or (17, 18); seq = list(range(0, 18)) + [a + i % (b - a) for i in range(cao - 32)] + list(range(18, 32)); T, P = t.load(), im.load()
    for j, s in enumerate(seq):
        for x in range(x0, x1):
            if 0 <= x < im.width and 0 <= y + j < im.height and T[x % 16, s][3]:
                P[x, y + j] = T[x % 16, s]


def lat_san(im, cot, hang, x0, x1, y0, y1, bong=True, trai=False):
    """lát sàn đúng bộ ô LimeZu: hàng sát tường dùng ô có bóng, cột sát vách trái dùng ô bóng trái, còn lại ô trơn"""
    F, P = FLOORS.crop((cot * 64, hang * 32, cot * 64 + 48, hang * 32 + 32)).load(), im.load()
    for y in range(max(0, y0), min(im.height, y1)):
        for x in range(max(0, x0), min(im.width, x1)):
            tr, tren = trai and x - x0 < 16, bong and y - y0 < 16
            P[x, y] = F[(0 if tr else 16) + (x - x0) % 16, (0 if tren else 16) + (y - y0) % 16]


def dan(im, h, cx, by, bong=False):
    """dán đồ: giữa đáy ở (cx, by). bong: đổ bóng mỏng xuống sàn"""
    h = hinh(h) if isinstance(h, str) else h; x, y = int(round(cx - h.width / 2)), int(by - h.height)
    if bong:
        A, P = h.load(), im.load()
        for j in range(max(0, h.height - 8), h.height):
            for i in range(h.width):
                X, Y = x + i + 1, y + j + 2
                if A[i, j][3] and 0 <= X < im.width and 0 <= Y < im.height:
                    p = P[X, Y]; P[X, Y] = (int(p[0] * .82), int(p[1] * .8), int(p[2] * .85), 255)
    im.alpha_composite(h, (max(0, x), max(0, y)), (max(0, -x), max(0, -y)))


def bac_thang(cao, kieu=(25, 26, 27)):
    """một vế cầu thang LimeZu (Condominium) cao đúng số điểm cần: giữ chân thang, lặp thêm khúc bậc ở trên"""
    m = [N._dai("cd", k) for k in kieu]; b = (min(q.getbbox()[1] for q in m), max(q.getbbox()[3] for q in m)); m = [q.crop((q.getbbox()[0], b[0], q.getbbox()[2], b[1])) for q in m]
    t = Image.new("RGBA", (sum(q.width for q in m), b[1] - b[0])); x = 0
    for q in m:
        t.alpha_composite(q, (x, 0)); x += q.width
    if t.height >= cao:
        return t.crop((0, t.height - cao, t.width, t.height))
    o = Image.new("RGBA", (t.width, cao)); o.alpha_composite(t, (0, cao - t.height)); y = cao - t.height
    while y > 0:                                          # khúc bậc lặp lại mỗi 4 điểm một bậc
        k = min(12, y); o.paste(t.crop((0, 12, t.width, 12 + k)), (0, y - k)); y -= k
    return o


LAU = Image.open(N.MI / "Theme_Sorter/17_Visibile_Upstairs_System_16x16.png").convert("RGBA")


def lan_can(w, go=False):
    """lan can LimeZu dài w điểm: hai đầu có mấu, giữa lặp mỗi 8 điểm một khúc"""
    y = 288 if go else 352; o = Image.new("RGBA", (w, 14)); o.paste(LAU.crop((130, y, 136, y + 14)), (0, 0)); x = 6
    while x < w - 7:
        o.paste(LAU.crop((136, y, 136 + min(8, w - 7 - x), y + 14)), (x, 0)); x += 8
    o.paste(LAU.crop((200, y, 207, y + 14)), (w - 7, 0)); return o


@mg
def leo():
    """Leo 25 tầng: cầu thang bộ chung cư. Mỗi tầng 84 điểm: gờ sàn tầng trên 8, tường 32, hành lang 44. Vế thang so le trái phải quanh giữa phòng thang.
    Giữa (x 108..212) là buồng thang, hai bên mỗi bên hai căn hộ. Chỗ tường trống cạnh vế thang (mặt đối diện) dành cho game vẽ cửa sổ hoặc bảng số tầng."""
    H, W, T, CX, DX, HL = 84, 320, 25, 160, 27, 44
    TREN, DUOI = 60, 60
    im = Image.new("RGBA", (W, TREN + H * T + DUOI), TOI); R = random.Random(8)
    yw = lambda f: TREN + (T - f) * H + 40                  # chân tường tầng f
    tuong = [(0, 4), (1, 15), (0, 7), (0, 6), (0, 3)]; san = [(1, 15), (1, 15), (1, 1), (1, 1), (1, 3)]
    for f in range(1, T + 1):
        y = yw(f); k = (f - 1) // 5
        lat_tuong(im, *tuong[k], 0, W, y - 32); lat_san(im, *san[k], 0, W, y, y + HL)
        d = im.load()
        for x in range(W):                                   # gờ sàn tầng trên: mặt gờ trắng, viền tối
            for j in range(8):
                d[x, y - 40 + j] = INK if j in (0, 7) else (248, 248, 248, 255) if j < 6 else (214, 212, 222, 255)
    for x in range(W):
        for j in range(8):
            im.putpixel((x, yw(1) + HL + j), INK if j in (0, 7) else (248, 248, 248, 255))
    # mỗi tầng: trái hai căn hộ, bảng số tầng, buồng thang, phải thang máy với một căn hộ. Đồ trước cửa đổi theo tầng
    cay = ["lr:16", "lr:17", "lr:13", "lr:14", "gr:443", "gr:452"]; tham = ["cd:69", "cd:70", "cd:64", "cd:66"]
    may = khung("animated_elevator_door_entrance_1", 32, 0)[0]
    bang = N.khung_nho(Image.new("RGBA", (15, 10), (250, 240, 214, 255)))
    vat = {2: "e:gs:Box_9", 3: "cl:426", 4: "f:props/ghe-dau", 6: "e:gs:Box_1", 7: "cl:195", 9: "gr:436", 10: "lr:45", 11: "cl:194", 13: "ms:47", 14: "cd:71", 15: "gr:457", 17: "cl:430", 18: "e:gs:Box_10", 20: "gr:448", 22: "cl:193", 23: "gr:456", 24: "cd:71"}
    for f in range(1, T + 1):
        y = yw(f)
        for i, x in enumerate((26, 76, 294)):
            if f == 1 and i < 2:
                continue
            dan(im, "cd:86" if (f * 3 + i) % 4 == 0 else "cd:85", x, y + 1)
            if R.random() < .8:
                dan(im, R.choice(tham), x, y + 11)
        dan(im, bang, 99, y - 13)
        dan(im, may, 236, y); dan(im, "cf:36", 258, y - 12)      # cửa thang máy, nút bấm
        if f in vat:
            dan(im, vat[f], 51, y + 9, True)
        elif f > 1:
            dan(im, R.choice(cay), 51, y + 9, True)
        if f % 3 == 0:
            dan(im, "cf:59", 271, y - 3)                         # bình chữa cháy treo tường
        elif f % 3 == 1 and f != 19:
            dan(im, R.choice(cay[:4]), 270, y + 9, True)
        thap = CX + (DX if (f - 1) % 2 else -DX)               # lan can dọc mép hành lang, chừa chỗ vế thang đi lên
        if f > 1:
            a, b = thap - 24, thap + 24; trai, phai = lan_can(a + 6), lan_can(W - b + 6)
            im.alpha_composite(trai.crop((6, 0, a + 6, 14)), (0, y + HL - 11)); im.alpha_composite(phai.crop((0, 0, W - b, 14)), (b, y + HL - 11))
    y = yw(1); dan(im, "cd:80", 30, y + 4, True); dan(im, "cd:76", 66, y + 4, True); dan(im, "lb:33", 48, y - 18)      # sảnh: tủ thư, bảng thông báo
    dan(im, "lr:28", 236, y - 12)                                # tờ giấy dán cửa thang máy
    y = yw(T); lat_san(im, 0, 3, 0, W, 0, TREN, False)           # sân thượng: dây phơi, bồn nước
    im.alpha_composite(lan_can(W + 12).crop((6, 0, W + 6, 14)), (0, TREN - 11))
    for h, x, b in (("e:tp:Hanging_Clothes_5", 60, 40), ("e:tp:Hanging_Clothes_7", 252, 42), ("e:mk:Air_Conditioner_Unit_3", 160, 36)):
        dan(im, h, x, b, True)
    thang = bac_thang(46)
    for f in range(1, T):                                    # vế thang từ tầng f lên f + 1
        dan(im, thang, CX + (DX if f % 2 else -DX), yw(f) + 5)
    xe, dep, vot, tieu = gemini("do-1-chup.png")
    for t, h in (("bag", hinh("e:tp:Small_Trash_Pile_1")), ("bicycle", xe), ("plant", hinh("lr:14")), ("sandals", dep), ("box", hinh("e:gs:Box_9")), ("vot", vot), ("phi-tieu", tieu), ("cua-so", cua_so().crop(cua_so().getbbox())), ("chai-nuoc", hinh("kt:265"))):
        luu(h, t)
    luu(im, "leo"); return im


def dem(im, den, T=(.40, .40, .62), D=(5, 7, 24)):
    """tô đêm: nhân màu lạnh rồi cộng quầng đèn. den: (x, y, bán kính, độ sáng 0..1, màu nhân), quầng dẹt theo mặt đất"""
    a = np.asarray(im).astype(float); H, W = a.shape[:2]; Y, X = np.mgrid[0:H, 0:W]; k = np.zeros((H, W)); mau = np.zeros((H, W, 3))
    for x, y, r, s, m in den:
        q = np.clip(1 - np.sqrt((X - x) ** 2 + ((Y - y) * 1.25) ** 2) / r, 0, 1); q = q * q * (3 - 2 * q) * s
        mau += q[..., None] * np.array(m); k = k + q
    mau /= np.maximum(k, 1e-6)[..., None]; k = np.minimum(k, 1)[..., None]
    toi = a[..., :3] * np.array(T) + np.array(D); a[..., :3] = np.clip(toi * (1 - k) + a[..., :3] * mau * k, 0, 255); return Image.fromarray(a.astype(np.uint8)).copy()


def kinh_sang(im, goc, vung, mau=((252, 214, 128), (232, 172, 92))):
    """ô kính nào nằm trong vung (x0, y0, x1, y1) thì đổi sang màu đèn vàng trong nhà. goc: hình lúc ban ngày để dò ô kính"""
    G, P = np.asarray(goc).astype(int), im.load(); x0, y0, x1, y1 = vung
    for y in range(max(0, y0), min(im.height, y1)):
        for x in range(max(0, x0), min(im.width, x1)):
            r, g, b = G[y, x][:3]
            if b > 118 and b - r > 14 and g > 96:
                P[x, y] = (mau[0] if (y - y0) < (y1 - y0) * .55 else mau[1]) + (255,)


def co(im, y0=0):
    """trải cỏ LimeZu, rải ít cụm cỏ với hoa cho đỡ trơn"""
    im.paste(map21.GRASS, (0, y0, im.width, im.height))


CX = Image.open(N.MI.parents[1] / "4_User_Interface_Elements/UI_thinking_emotes_animation_16x16.png").convert("RGBA")
EMO = {"tim": (4, 2), "than": (0, 5), "hoi": (2, 5), "cau": (0, 9), "cham": (2, 9), "do-mat": (4, 9), "mo-hoi": (6, 9), "nhac": (6, 7), "lap-lanh": (4, 6)}


def cam_xuc():
    """bong bóng biểu cảm của LimeZu, mỗi loại hai khung nhún: mg/emo-<tên>.png (32x16)"""
    for k, (x, y) in EMO.items():
        o = Image.new("RGBA", (32, 16))
        for i in range(2):
            o.paste(CX.crop(((x + i) * 16, y * 16, (x + i) * 16 + 16, y * 16 + 16)), (i * 16, 0))
        o.save(OUT / f"emo-{k}.png")


def doc_sach():
    """anh shipper cầm sách đọc (hàng "reading" của LimeZu) với cầm điện thoại (hàng "phone"), tô lại màu áo nón như make_shipper_limezu.py.
    shipper-doc: 0..5 đọc, 6..11 lật trang. shipper-dt: 0..5 giơ máy (lặp), 6..8 đang móc máy ra"""
    ns = {"__file__": str(ROOT / "art/src/make_shipper_limezu.py")}; exec((ROOT / "art/src/make_shipper_limezu.py").read_text(encoding="utf-8").split("\ndef save(name")[0], ns)
    fr = []
    for i in range(12):
        f = ns["recolor"](ns["raw"](7, i)); f.alpha_composite(ns["raw"](7, 14 + i)); fr.append(f)
    dt = [ns["recolor"](ns["raw"](6, i)) for i in (3, 4, 5, 6, 7, 8, 0, 1, 2)]      # màu cái máy không trùng màu áo nên tô lại không đụng tới
    for ten, bo in (("shipper-doc", fr), ("shipper-dt", dt)):
        d = ROOT / "art/final/anim" / ten; d.mkdir(exist_ok=True)
        for i, f in enumerate(ns["trim"](bo)):
            f.save(d / f"f{i}.png")


def hang_xom(ten, kieu, T, chan=0):
    """dải 6 khung một người cầm điện thoại (gs hàng 1) hay đứng chơi, tô tối sẵn cho hợp cảnh đêm: mg/<ten>.png"""
    if kieu == "dt":
        g = Image.open(ROOT / f"art/final/anim/gs/{chan}.png").convert("RGBA").crop((0, 32, 96, 64))
    else:
        g = Image.new("RGBA", (96, 32))
        for i in range(6):
            f = Image.open(ROOT / f"art/final/anim/ped-{chan}-idle-down/f{i}.png").convert("RGBA"); g.alpha_composite(f, (i * 16, 32 - f.height))
    a = np.asarray(g).astype(float); a[..., :3] = np.clip(a[..., :3] * np.array(T) + np.array([4, 5, 16]), 0, 255); luu(Image.fromarray(a.astype(np.uint8)), ten)


@mg
def tho():
    """Đọc thơ dưới hiên nhà Lan, buổi tối: căn nhà gỗ có hiên của bộ Villas, đèn cửa vàng, hai bên hàng rào trắng với nhà hàng xóm.
    Mặt hiên y 94..126, lối vô x 126..174. Khung gỗ của game che y dưới 21 và từ 133 trở xuống. tho-truoc: lớp đứng trước hàng xóm (rào, bông, chậu)."""
    im = Image.new("RGBA", (320, 180), TOI); co(im); V = lambda k: map21.pic("vi:" + k)
    R = random.Random(5); TV = map21.TS / "7_Villas_Singles_16x16"; nha = lambda k: Image.open(TV / f"ME_Singles_Villas_16x16_Villa_{k}.png").convert("RGBA")
    for x, y in [(R.randrange(4, 316), R.randrange(84, 178)) for _ in range(34)]:
        dan(im, V("Villa_Yard_Props_" + R.choice("4589")), x, y)
    for k, x in ((2, -66), (4, 268)):                         # hai nhà hàng xóm
        im.alpha_composite(nha(k).crop((max(0, -x), 118, 144, 208)), (max(0, x), 4))
    dan(im, V("Tree_1"), 84, 84); dan(im, V("Tree_1"), 254, 86)
    for i in range(5):                                       # lối đi từ hiên ra cổng
        for j in range(3):
            im.paste(map21.STONE[(i % 2) + (j % 2) * 2], (126 + j * 16, 122 + i * 16))
    im.alpha_composite(nha(3), (110, -78)); tr = Image.new("RGBA", im.size)
    for x0, n in ((0, 6), (256, 4)):                           # hàng rào trắng, hàng xóm đứng phía sau
        dan(tr, map21.rao_ngang("trang", n, "noi" if x0 == 0 else "goc", "goc" if x0 == 0 else "noi"), x0 + n * 8, 116)
    for k, x, y in (("Villa_Yard_Flowers_5", 14, 130), ("Villa_Yard_Flowers_7", 46, 129), ("Villa_Yard_Flowers_4", 76, 131), ("Villa_Yard_Flowers_5", 272, 130), ("Villa_Yard_Flowers_8", 304, 129)):
        dan(tr, V(k), x, y)
    dan(tr, "e:tp:Street_Lamp_5", 104, 126); dan(tr, V("Potted_Plant_1"), 120, 133); dan(tr, V("Potted_Plant_2"), 180, 133)
    for k, x in (("Hanging_Flowers_5", 194), ("Hanging_Flowers_1", 212)):
        dan(tr, V(k), x, 118)
    im.alpha_composite(tr); ngay = im.copy(); cot = map21.pic("tp:Street_Lamp_5"); print("cột đèn", cot.size)
    im = dem(im, [(150, 102, 80, 1.0, (1.05, .96, .80)), (206, 92, 42, .8, (1.05, .96, .80)), (104, 118, 46, .8, (1.02, .95, .80)), (104, 128 - cot.height, 20, 1.0, (1.1, 1.05, .95))])
    for v in ((143, 70, 156, 88), (174, 70, 206, 84), (112, 16, 240, 40), (140, 53, 160, 62), (0, 20, 70, 70)):
        kinh_sang(im, ngay, v)
    p = im.load()                                            # bóng đèn đường đang sáng
    for y in range(11, 17):
        for x in range(4, 10):
            if min(cot.getpixel((x, y))[:3]) > 120:
                p[97 + x, 126 - cot.height + y] = (255, 236, 168, 255)
    luu(im, "tho"); t, A, B = Image.new("RGBA", im.size), tr.load(), im.load(); T = t.load()
    for y in range(180):
        for x in range(320):
            if A[x, y][3]:
                T[x, y] = B[x, y]
    luu(t.crop((0, 60, 320, 136)), "tho-truoc"); cam_xuc(); doc_sach(); toi = (.62, .62, .82)
    for i, (k, w) in enumerate((("sau", "dt"), ("dinga", "dt"), ("nhoc", "di"), ("ut", "dt"), ("long", "dt"))):
        hang_xom(f"hx-{i}", w, toi, k)
    luu(hinh("gr:474").crop((0, 0, 16, 14)), "bo-hoa"); return im


def bo_do(n, loc, x0, y0, w, h):
    """gom mấy món đồ của một căn nhà (make_nha_v22) thành một lớp, cắt theo khung nhìn. loc(id, chân) trả True thì lấy"""
    o = Image.new("RGBA", n.im.size)
    for d in sorted(n.do, key=lambda d: d[3] + (d[6] if d[6] > -900 else -200)):
        if loc(d[0], d[3]):
            m = d[1][0] if isinstance(d[1], list) else d[1]; dan(o, m, d[2], d[3])
    return o.crop((x0, y0, x0 + w, y0 + h))


@mg
def ba_video():
    """Chỉ bà Tư gọi video: góc bàn ăn trong nhà bà (đúng căn nhà ở make_nha_v22), nhìn từ dưới tấm ảnh thờ trở xuống. Lớp: bv-nen, bv-ghe (hai cái ghế), bv-ban (bàn với chén)"""
    giu = N.la_co, N.anh_bac; N.la_co = N.anh_bac = lambda: Image.new("RGBA", (22, 22))      # khung nhìn không tới được chỗ treo cờ với ảnh Bác thì đừng để lòi một mẩu
    n = N.NHA["ba_tu"](); N.la_co, N.anh_bac = giu; X0, Y0, W, H = 8, 30, 226, 98; im = Image.new("RGBA", (320, 180), (163, 90, 55, 255)); ban = ("ban-an", "chen-1", "chen-2")
    im.paste(n.im.crop((X0, Y0, X0 + W, Y0 + H)), (0, 21)); im.alpha_composite(bo_do(n, lambda k, y: k not in ban and not k.startswith("ghe-t") and k not in ("ghe-phai", "chen-3"), X0, Y0, W, H), (0, 21))
    luu(im, "bv-nen"); luu(bo_do(n, lambda k, y: k in ("ghe-trai", "ghe-phai"), X0, Y0, W, H), "bv-ghe"); luu(bo_do(n, lambda k, y: k in ban, X0, Y0, W, H), "bv-ban")
    b = Image.new("RGBA", (74, 135)); co(b); R = random.Random(3)             # hình nền điện thoại của bà: vườn bông
    for j, k in enumerate((5, 6, 4, 8, 7, 9, 5, 6)):
        for i in range(3):
            dan(b, "e:vi:Villa_Yard_Flowers_%d" % (4 + (k + i * 2) % 6), 10 + i * 29 + (j % 2) * 9 - 4, 20 + j * 19)
    luu(b, "bv-hinh-nen")
    p = Image.new("RGBA", (72, 134)); lat_tuong(p, 1, 3, 0, 72, 0, 96); lat_san(p, 1, 9, 0, 72, 96, 134)      # phòng anh Hiếu bên Úc, thấy sau lưng lúc gọi video
    dan(p, cua_so(), 20, 44); dan(p, "lr:57", 14, 104, True); dan(p, "lr:45", 60, 106, True); luu(p, "bv-uc"); return im


@mg
def ca_phe():
    """Chụp lén: quán cà phê. Quầy pha chế bên trái, bàn của anh Tuấn giữa phòng (hai người quay lưng về phía mình), bàn mình góc trái dưới.
    cp-quay: quầy vẽ đè lên chân người pha chế; cp-ghe: ghế đẩu của hai người, game vẽ đè lên chân người ngồi quay lưng"""
    W, H, Y = 320, 180, 64; im = Image.new("RGBA", (W, H), TOI); lat_tuong(im, 0, 8, 0, W, -20, Y + 20, (10, 18)); lat_san(im, 0, 12, 0, W, Y, H)
    dan(im, "ic:13", 26, 63); dan(im, "ic:15", 60, 58); dan(im, "kt:271", 90, 55); dan(im, "kt:268", 106, 53); dan(im, "kt:270", 121, 54)
    dan(im, cua_so(), 160, 60); dan(im, "kt:269", 206, 50); dan(im, "kt:268", 218, 53); dan(im, cua_so(), 254, 60)
    qu = Image.new("RGBA", (136, 60))                          # quầy: mặt gỗ, bên dưới là hộc tủ
    for i in range(7):
        dan(qu, N.ke_bep("kt:66", "kt:94" if i % 3 == 1 else "kt:93"), 12 + i * 16, 60)
    dan(qu, "kt:179", 14, 45); dan(qu, "kt:185", 31, 46); dan(qu, "kt:397", 49, 45); dan(qu, "kt:408", 100, 47); luu(qu, "cp-quay")
    ghe = lambda x, y, k: dan(im, k, x, y, True)
    ghe(26, 124, "kt:280"); ghe(74, 124, "kt:284"); dan(im, dat_len(hinh("kt:310"), (hinh("kt:396"), -5, 12), (hinh("kt:403"), 7, 12)), 50, 127, True)       # bàn khách bên trái
    dan(im, "lr:14", 208, 84, True); dan(im, "lr:90", 292, 76, True); dan(im, "lr:13", 312, 88, True)
    dan(im, dat_len(hinh("kt:336"), (hinh("kt:395"), -9, 12), (hinh("kt:405"), 1, 13), (hinh("kt:395"), 11, 12)), 161, 116, True)                            # bàn của hai người
    ghe(227, 92, "kt:280"); ghe(275, 92, "kt:284"); dan(im, dat_len(hinh("kt:310"), (hinh("kt:398"), 0, 14)), 251, 95, True)
    dan(im, dat_len(hinh("kt:311"), (hinh("kt:395"), -7, 12), (hinh("kt:404"), 5, 13)), 74, 160, True); dan(im, "f:props/ghe-dau", 42, 156, True)
    luu(im, "cp-nen"); luu(hinh("f:props/ghe-dau"), "cp-ghe"); return im


def ghi(ten, **k):
    p = OUT / "mg.json"; j = json.loads(p.read_text(encoding="utf-8")) if p.exists() else {}; j[ten] = k; p.write_text(json.dumps(j, ensure_ascii=False), encoding="utf-8")


if __name__ == "__main__":
    for ten in sys.argv[1:] or list(MG):
        MG[ten]()
