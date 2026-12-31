"""Bản 2.1.1: hình mới cho các trò chơi phụ ở bản giờ thật (MgMoi.cs và các file Mg*.cs). Ghép toàn bộ từ LimeZu Modern Interiors / Exteriors (bắt buộc credit), không vẽ tay.
Nền 1x, game phóng 2 lần. Ra: art/final/props/mg/*.png, mg.json.  Luật chơi, toạ độ chơi nằm trong file C# của từng trò, ở đây chỉ có hình.
Chạy:  python -X utf8 art/src/make_mg_v22.py [tên trò...]   rồi  python -X utf8 art/work/v21/sync.py"""
import json
import random
import sys

import numpy as np
from PIL import Image, ImageDraw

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


def xe_dung(mau="", h=3):
    """xe máy dựng không người (màu: "", "-wave", "-dien", "-exciter"; h như map21_phuong.xe_may)"""
    import map21_phuong as F
    class C: sp = {}; add = lambda s, n, q: None
    n = F.xe_may(C(), mau, h); return F._XE[n]


def o_duong(ten, phuong="hem_roi"):
    """ô 16x16 của bộ đường, vỉa hè trong bản đồ"""
    j = json.loads((ROOT / f"art/final/tiles/tiles-road-{phuong}.json").read_text(encoding="utf-8"))["tiles"][ten]
    return Image.open(ROOT / f"art/final/tiles/tiles-road-{phuong}.png").convert("RGBA").crop((j[0] * 16, j[1] * 16, j[0] * 16 + 16, j[1] * 16 + 16))


HEM_W, HEM_H, HEM_DU, HEM_NGO = 114, 128, 24, 44        # một đoạn dãy nhà: rộng, cao; phần mái lấn lên đoạn trên; bề cao miệng hẻm rẽ


def rut_mai(h, cao, tu=8, toi=.5):
    """nhà cao quá thì bỏ bớt mấy hàng mái ở chỗ hoa văn lặp lại (hàng trên với hàng dưới vết cắt giống nhau nhất), không thu nhỏ"""
    a = np.asarray(h).astype(int); bo = h.height - cao
    if bo <= 0:
        return h
    tot = min(((np.abs(a[y - 1:y + 2] - a[y + n - 1:y + n + 2]).sum() + abs(n - bo) * 60, y, n) for n in range(max(1, bo - 4), bo + 5) for y in range(tu, int(h.height * toi) - n)), default=None)
    if not tot:
        return h
    _, y, n = tot; o = Image.new("RGBA", (h.width, h.height - n)); o.paste(h.crop((0, 0, h.width, y)), (0, 0)); o.paste(h.crop((0, y + n, h.width, h.height)), (0, y)); return o


def doan_hem(phai, nha, do, ngo=False):
    """một đoạn dãy nhà bên hẻm. nha: (tên nhà, cách mép đường); do: [(hình, x tính từ mép đường, đáy tính từ chân đoạn)]; ngo: chân đoạn là miệng hẻm rẽ lát gạch"""
    im = Image.new("RGBA", (HEM_W, HEM_H + HEM_DU), (0, 0, 0, 0)); nen, bia = o_duong("sidewalk-grey"), o_duong("edge-w" if phai else "edge-e"); mep = 0 if phai else HEM_W - 16
    for y in range(HEM_DU, HEM_DU + HEM_H, 16):
        for x in range(0 if phai else HEM_W % 16 - 16, HEM_W, 16):
            im.paste(nen, (x, y))
        im.paste(bia, (mep, y))
    X = (lambda d: d) if phai else (lambda d: HEM_W - d)
    if ngo:                                                 # miệng hẻm: gạch tàu đỏ, viền theo bộ ô của tờ Terrains, mở ra phía đường
        kit = map21.M.block_set(304, 672); y0 = HEM_DU + HEM_H - HEM_NGO
        for j in range(3):
            for x in range(0 if phai else HEM_W % 16 - 16, HEM_W, 16):
                k = "N" if j == 0 else "S" if j == 2 else "full"; o = kit[k]; cao = 16 if j < 2 else HEM_NGO - 32
                o = o.crop((0, 16 - cao, 16, 16)) if j == 2 else o; q = (x, y0 + (j * 16 if j < 2 else 32)); im.paste(Image.alpha_composite(im.crop((*q, q[0] + 16, q[1] + o.height)), o), q)
    day = HEM_DU + HEM_H - (HEM_NGO + 3 if ngo else 22)
    im.info["nha"] = []
    for ten, d in nha:
        h = rut_mai(hinh("f:buildings/" + ten), 78 if ngo else 98); im.info["nha"].append((ten, X(d) if phai else X(d) - h.width, day)); im.alpha_composite(h, (X(d) if phai else X(d) - h.width, day - h.height)) if (X(d) if phai else X(d) - h.width) >= 0 else im.alpha_composite(h.crop((h.width - X(d), 0, h.width, h.height)), (0, day - h.height))
    for h, d, b in do:
        dan(im, h, X(d), HEM_DU + HEM_H - b, True)
    return im


@mg
def hem():
    """Cắt đuôi trong hẻm: mặt đường, sáu đoạn dãy nhà mỗi bên, thêm đoạn có miệng hẻm rẽ. Game nối các đoạn lại khi xe chạy"""
    r = random.Random(5); d = Image.new("RGBA", (92, 128)); A = [o_duong(f"road-{i}") for i in range(4)]
    for y in range(0, 128, 16):
        for x in range(-2, 92, 16):
            d.paste(r.choice(A), (x, y))
    dan(d, "e:tp:Manhole_1", 30, 44); dan(d, "e:tp:Manhole_5", 10, 104); luu(d, "hem-duong"); luu(dem(d, [], (.42, .42, .64)), "hem-dem-duong")
    xe = xe_dung; P = "e:tp:"
    ghe = "f:props/ghe-dau"; ban = "e:xe:Street_Food_Table_"
    T = [doan_hem(False, [("m1-nha-5", 14)], [(P + "Pot_3", 90, 13), (xe("-wave", 3), 22, 6), (xe("", 3), 40, 6), (P + "Small_Closed_Trash_Can", 102, 7)]),
         doan_hem(False, [("m1-lau-9", 98), ("m2-q-com", 14)], [(ghe, 46, 6), (ban + "2", 58, 5), (ghe, 70, 6), (P + "Pot_3", 101, 12), (P + "Hydrant_1", 12, 6)]),
         doan_hem(False, [("m1-nha-11", 14)], [(P + "Small_Trash_Pile_2", 96, 6), (P + "Bench_1", 40, 8), (P + "Pot_3", 18, 11)]),
         doan_hem(False, [("m1-lau-18", 98), ("m2-q-flower", 14)], [(P + "Small_Full_Trash_Can", 98, 6), (xe("-dien", 1), 22, 6)]),
         doan_hem(False, [("m1-nha-12", 14)], [(P + "Hanging_Clothes_5", 112, 8), (P + "Pot_4", 50, 12), (P + "Pot_3", 38, 12), (P + "Small_Closed_Trash_Can", 20, 7)]),
         doan_hem(False, [("m1-lau-13", 98), ("m2-q-pho", 14)], [(ghe, 22, 6), (ban + "7", 34, 5), (ghe, 46, 6), (xe("-exciter", 3), 76, 6), (P + "Pot_3", 102, 12)])]
    Q = [doan_hem(True, [("m1-nha-3", 14)], [(P + "Hanging_Clothes_7", 98, 8), (P + "Pot_4", 20, 12), (P + "Small_Full_Trash_Can", 32, 6)]),
         doan_hem(True, [("m2-shop-9", 14)], [(xe("-exciter", 1), 30, 6), (xe("", 1), 48, 6), (xe("-wave", 1), 66, 6), (P + "Pot_3", 98, 12)]),
         doan_hem(True, [("m1-lau-1", 98), ("m2-q-tea", 14)], [(ghe, 32, 6), (ban + "4", 44, 5), (ghe, 56, 6), ("e:xe:Fruit_Flowers_Cart_2", 92, 4)]),
         doan_hem(True, [("m1-nha-7", 14)], [(P + "Small_Trash_Pile_3", 98, 6), (P + "Hydrant_1", 14, 6), (xe("-dien", 3), 78, 6)]),
         doan_hem(True, [("m1-lau-16", 98), ("m2-q-pizza", 14)], [("e:xe:Street_Food_Cart_6", 82, 4), (P + "Pot_3", 20, 12), (P + "Pot_4", 30, 12)]),
         doan_hem(True, [("m1-nha-1", 14)], [(P + "Bench_1", 86, 8), (P + "Pot_4", 22, 12), (P + "Pot_3", 32, 12)])]
    for i in range(6):
        luu(T[i], f"hem-t{i}"); luu(Q[i], f"hem-p{i}"); luu(hem_dem(T[i]), f"hem-dem-t{i}"); luu(hem_dem(Q[i]), f"hem-dem-p{i}")
    for q, ten in ((doan_hem(False, [("m1-nha-6", 14)], [], True), "tm"), (doan_hem(True, [("m1-nha-9", 14)], [], True), "pm")):
        luu(q, "hem-" + ten); luu(hem_dem(q), "hem-dem-" + ten)
    im = Image.new("RGBA", (320, 128 * 3 + 24)); H = [("t4", "p4"), ("t5", "p5"), ("tm", "p0")]                # hình xem thử
    for i, (a, b) in enumerate(H):
        im.paste(d, (114, 24 + i * 128)); im.alpha_composite(Image.open(OUT / f"hem-{a}.png"), (0, i * 128)); im.alpha_composite(Image.open(OUT / f"hem-{b}.png"), (206, i * 128))
    return im


def cham(hang, bang):
    """chấm từng điểm theo bảng chữ, '.' là trong suốt"""
    im = Image.new("RGBA", (max(map(len, hang)), len(hang)))
    for y, h in enumerate(hang):
        for x, k in enumerate(h):
            if k != ".":
                im.putpixel((x, y), tuple(bytes.fromhex(bang[k])) + (255,))
    return im


LON = {"7": "27254c", "0": "d8dde0", "1": "b4b9bd", "2": "848d9e", "4": "585e7a", "5": "e4252c", "3": "f75d51", "6": "bc1a29"}     # màu lấy từ tờ lon-1x.png của Gemini
BANH = {"7": "27254c", "0": "fcb574", "2": "fc8630", "4": "e85d28"}
def lon_nghieng(goc):
    """cái lon 10x14 đang lộn, chấm theo khung lon-bay.png của Gemini: tính từng điểm nằm ở khúc nào của lon, không xoay ảnh"""
    import math
    n = 17; im = Image.new("RGBA", (n, n)); s, c = math.sin(math.radians(goc)), math.cos(math.radians(goc)); trong = {}
    for y in range(n):
        for x in range(n):
            dx, dy = x - n // 2, y - n // 2; u, v = -dx * s + dy * c, dx * c + dy * s           # u dọc thân lon (âm là miệng), v ngang thân
            nap = (v / 4.6) ** 2 + ((u + 4.6) / 2.3) ** 2; cong = 4.9 + 1.5 * math.sqrt(max(0, 1 - (v / 4.6) ** 2))
            if nap <= 1:
                trong[x, y] = "2" if (v / 3.2) ** 2 + ((u + 4.6) / 1.3) ** 2 <= 1 else "0"
            elif abs(v) <= 4.6 and -4.6 <= u <= cong:
                k = u - (cong - 4.9); trong[x, y] = ("0" if v < -2 else "1" if v < 2 else "2") if k < -1.9 or k > 3 else "3" if -3.4 < v < -2 else "5" if v < 2.2 else "6"
    for (x, y), k in trong.items():
        im.putpixel((x, y), tuple(bytes.fromhex(LON[k])) + (255,))
        for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            q = (x + a, y + b)
            if q not in trong and 0 <= q[0] < n and 0 <= q[1] < n:
                im.putpixel(q, tuple(bytes.fromhex(LON["7"])) + (255,))
    return im.crop(im.getbbox())


def quay_keo(ten, w):
    """kéo dài quầy hội chợ ngoài phố (fest/fair-*.png) tới w điểm: trả về (mái, cột với mặt quầy). Hai đầu giữ nguyên cột, giữa lặp sọc mái 8 điểm, sọc khăn 3 điểm"""
    q = Image.open(ROOT / f"art/final/fest/{ten}.png").convert("RGBA"); W = q.width; o = Image.new("RGBA", (w, q.height))
    for x in range(w):
        for y in range(8, q.height):
            k = x if x < 8 else W - (w - x) if x >= w - 8 else 8 + x % 8 if y < 20 else 8 + x % 3 if y < 35 else 12 + x % 3
            if y >= 20 or 8 <= x < w - 8 or x < 8 or x >= w - 8:
                o.putpixel((x, y), q.getpixel((k, y)))
    return o.crop((0, 8, w, 20)), o.crop((0, 20, w, 46))


def den_sang(im, day, *xs):
    """thắp bóng cho mấy cây đèn đường Street_Lamp_5 đã dán ở (x, day)"""
    p, cot = im.load(), hinh("e:tp:Street_Lamp_5")
    for x0 in xs:
        for y in range(11, 17):
            for x in range(3, 11):
                X = x0 - cot.width // 2 + x
                if x < cot.width and min(cot.getpixel((x, y))[:3]) > 120 and 0 <= X < im.width:
                    p[X, day - cot.height + y] = (255, 236, 168, 255)


def dai_nguoi(ten, ai, dang, T, D=(0, 0, 4)):
    """dải 6 khung một người đứng (dang: "" quay lưng, "-down" nhìn ra, "-side" nhìn phải), tô theo ánh đèn chỗ đứng: mg/<ten>.png"""
    g = Image.new("RGBA", (96, 32))
    for i in range(6):
        f = Image.open(ROOT / f"art/final/anim/ped-{ai}-idle{dang}/f{i}.png").convert("RGBA"); g.alpha_composite(f, (i * 16 + 8 - f.width // 2, 32 - f.height))
    a = np.asarray(g).astype(float); a[..., :3] = np.clip(a[..., :3] * np.array(T) + np.array(D), 0, 255); luu(Image.fromarray(a.astype(np.uint8)), ten)


@mg
def nem_lon():
    """Ném lon ở hội chợ đêm: quầy xanh giữa màn (đúng quầy ngoài phố, kéo rộng), trong có kệ quà với bàn để lon; hai bên là quầy bóng bay, quầy vớt cá, cây với đèn.
    Lớp: nl-nen, nl-ban (bàn để lon), nl-mai (mái, banh bay cao thì khuất sau mái), nl-quay (cột với mặt quầy). Chân lon ở y 112, bàn x 112..208."""
    W, H, X0, X1, Y = 320, 180, 84, 236, 90; im = Image.new("RGBA", (W, H), TOI); co(im); R = random.Random(12); V = lambda k: "e:vi:Villa_Yard_Props_" + k
    for _ in range(26):
        dan(im, V(R.choice("4589")), R.choice((R.randrange(2, 82), R.randrange(238, 318))), R.randrange(50, 92))
    for x, y, k in ((6, 74, 1), (76, 76, 3), (244, 76, 3), (314, 74, 1), (40, 62, 1), (280, 62, 1)):
        dan(im, f"e:tp:Tree_{k}", x, y)
    for j in range(6):                                       # sân gạch trước mấy quầy
        for i in range(20):
            im.paste(map21.STONE[(i % 2) + (j % 2) * 2], (i * 16, 94 + j * 16))
    d = im.load()
    for x in range(W):
        d[x, 93] = (92, 84, 92, 255); d[x, 94] = tuple(int(v * .8) for v in d[x, 94][:3]) + (255,)
    dan(im, "f:fest/fair-balloon", 40, 98); dan(im, "f:fest/fair-fish", 281, 98)
    for x in (8, 312):
        dan(im, "e:tp:Street_Lamp_5", x, 132, True)
    dan(im, "e:tp:Small_Closed_Trash_Can", 74, 118, True); dan(im, "by:22", 68, 88); dan(im, "by:24", 60, 86); dan(im, "e:tr:Pier_Crates_3", 250, 118, True)
    # trong quầy: vách ván, sàn gỗ, kệ quà hai bên
    lat_tuong(im, 1, 9, X0 + 2, X1 - 2, 24, Y - 24, (12, 28)); lat_san(im, 0, 14, X0 + 2, X1 - 2, Y, 148)
    van = hinh("kt:66").crop((1, 2, 15, 5))
    def ke(x0, x1, y, *do):
        for x in range(x0, x1):
            for j in range(5):
                im.putpixel((x, y + j), INK if j in (0, 4) or x in (x0, x1 - 1) else van.getpixel((x % 14, j - 1)))
            for j in (5, 6):
                im.putpixel((x, y + j), tuple(int(v * .75) for v in im.getpixel((x, y + j))[:3]) + (255,))
        for h, x in do:
            dan(im, h, x, y + 2)
    gau = Image.open(RAW / "cat/gau.png").convert("RGBA")
    ke(88, 130, 58, ("by:1", 98), (gau, 117)); ke(190, 232, 58, (gau, 203), ("by:2", 222))
    ke(88, 130, 81, ("f:props/room2-mo-thubong", 109)); ke(190, 232, 81, ("f:props/room2-choi-hiepsi", 204), ("f:props/room2-kv-hopnhac", 222))
    dan(im, "by:16", 147, 46); dan(im, "by:16", 173, 46)
    im = dem(im, [(160, 96, 128, 1.0, (1.04, .97, .86)), (40, 92, 62, .95, (1.05, .95, .84)), (281, 92, 62, .95, (1.05, .95, .84)), (8, 92, 34, .8, (1.05, .98, .84)), (312, 92, 34, .8, (1.05, .98, .84)), (60, 164, 110, .85, (1.0, .92, .84)), (260, 164, 110, .85, (1.0, .92, .84)), (160, 170, 70, .8, (1.0, .92, .84))])
    den_sang(im, 132, 8, 312)
    luu(im, "nl-nen")
    ban = Image.new("RGBA", (98, 25)); khuc = [N.ke_bep("kt:66", k) for k in ("kt:93", "kt:94")]
    for x in range(98):                                      # một tấm mặt bàn liền, bỏ viền từng khúc, dưới là hộc tủ
        ban.paste(khuc[0].crop((2 + x % 12, 0, 3 + x % 12, 25)), (x, 0)); k = khuc[(x // 14) % 2]; ban.paste(k.crop((1 + x % 14, 15, 2 + x % 14, 25)), (x, 15))
    for y in range(25):
        ban.putpixel((0, y), INK); ban.putpixel((97, y), INK)
    luu(ban, "nl-ban"); mai, quay = quay_keo("fair-can", X1 - X0); luu(mai, "nl-mai")
    keo_ra = Image.new("RGBA", (quay.width, 128)); keo_ra.alpha_composite(quay, (0, 128 - quay.height))
    for y in range(0, 128 - quay.height + 8):                  # cột cao lên tới mái
        keo_ra.paste(quay.crop((0, 4, 8, 5)), (0, y)); keo_ra.paste(quay.crop((quay.width - 8, 4, quay.width, 5)), (quay.width - 8, y))
    luu(keo_ra, "nl-quay")
    # cái lon với trái banh: hình Gemini to bằng nửa người nên chấm lại đúng cỡ
    luu(cham(["...77777...", ".770000177.", "70122222217", "70124422217", "71012222127", "72100111227", "75210112267", "75552222667", "75355555667", "75355555667", "75355555667", "75355555667", "72555556627", "72100111227", ".772111277.", "...77777..."], LON), "nl-lon")
    luu(cham(["..7777777777777.", ".70173355530017.", "7011733555300117", "7122755555511127", "7122755555511127", "7142755555511127", "7122755555511127", "7122755555522227", "7112766666622227", ".71276666662227.", "..7777777777777."], LON), "nl-lon-nam")
    luu(lon_nghieng(45), "nl-lon-bay"); luu(lon_nghieng(-20), "nl-lon-lech")
    luu(cham(["..7777..", ".700227.", "70022427", "70224247", "72242247", "74422447", ".744447.", "..7777.."], BANH), "nl-banh"); luu(cham([".7777.", "700227", "702427", "724247", "744447", ".7777."], BANH), "nl-banh-xa")
    # người: hai bên đứng coi, xa hơn là khách của hai quầy kia
    gan, xa = (.97, .92, .88), (.88, .82, .82)
    for i, (ai, dang, T) in enumerate((("nhoc", "", gan), ("tit", "", gan), ("coba", "", gan), ("girl", "", gan), ("long", "", gan), ("be", "", gan), ("duy", "", xa), ("lan", "", xa), ("sau", "", xa), ("ut", "", xa))):
        dai_nguoi(f"nl-k{i}", ai, dang, T)
    ns = {"__file__": str(ROOT / "art/src/make_shipper_limezu.py")}; exec((ROOT / "art/src/make_shipper_limezu.py").read_text(encoding="utf-8").split("\ndef save(name")[0], ns)
    g = Image.new("RGBA", (16 * 14, 32))                     # anh shipper quay lưng ném (hàng "throw" của LimeZu)
    for i in range(14):
        g.paste(ns["recolor"](ns["raw"](12, 14 + i)), (i * 16, 0))
    luu(g, "nl-nem"); xem = im.copy(); xem.alpha_composite(ban, (111, 99)); xem.alpha_composite(mai, (X0, 20)); xem.alpha_composite(keo_ra, (X0, 24))
    L = Image.open(OUT / "nl-lon.png")
    for r in range(3):
        for i in range(3 - r):
            dan(xem, L, 160 + (i - (2 - r) / 2) * 12, 112 - r * 14)
    return xem


def doi_mau_bong(im, mau):
    """bong bóng đỏ của Gemini đổi màu: điểm nào ngả đỏ thì lấy sắc mới, giữ nguyên chỗ sáng chỗ tối; viền tím than với đốm trắng giữ nguyên"""
    import colorsys
    o = im.copy(); p = o.load(); h1, s1, v1 = mau
    for y in range(o.height):
        for x in range(o.width):
            r, g, b, a = p[x, y]
            if a and r > 120 and r - max(g, b) > 45:
                h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255); p[x, y] = tuple(int(min(1, q) * 255) for q in colorsys.hsv_to_rgb((h1 + (0 if v > .8 else .02)) % 1, min(1, s * s1), min(1, v * v1))) + (a,)
    return o


@mg
def phi_tieu():
    """Phi tiêu bong bóng: quầy hồng rộng gần hết màn (quầy bóng bay ngoài phố kéo dài), bong bóng bay từ sau mặt quầy lên khuất sau mái. Trong quầy có vách sọc, kệ quà hai đầu, bình hơi với người bơm bóng.
    Lớp: dp-nen, dp-mai, dp-quay. Mặt quầy từ y 134, bong bóng bay trong x 42..278"""
    W, H, X0, X1, Y = 320, 180, 32, 288, 98; im = Image.new("RGBA", (W, H), TOI); co(im)
    for x, y, k in ((10, 66, 1), (312, 68, 3)):
        dan(im, f"e:tp:Tree_{k}", x, y)
    for j in range(6):
        for i in range(20):
            im.paste(map21.STONE[(i % 2) + (j % 2) * 2], (i * 16, 94 + j * 16))
    d = im.load()
    for x in range(W):
        d[x, 93] = (92, 84, 92, 255)
    dan(im, "f:fest/fair-prize", 2, 98); dan(im, "f:fest/fair-can", 318, 98)
    for x in (15, 305):
        dan(im, "e:tp:Street_Lamp_5", x, 134, True)
    lat_tuong(im, 1, 13, X0 + 2, X1 - 2, 24, Y - 24); lat_san(im, 1, 11, X0 + 2, X1 - 2, Y, 148)
    van = hinh("kt:66").crop((1, 2, 15, 5))
    def ke(x0, x1, y, *do):
        for x in range(x0, x1):
            for j in range(7):
                im.putpixel((x, y + j), tuple(int(v * .78) for v in im.getpixel((x, y + j))[:3]) + (255,) if j > 4 else INK if j in (0, 4) or x in (x0, x1 - 1) else van.getpixel((x % 14, j - 1)))
        for h, x in do:
            dan(im, h, x, y + 2)
    gau = Image.open(RAW / "cat/gau.png").convert("RGBA")
    ke(38, 84, 60, (gau, 50), ("by:3", 71)); ke(236, 282, 60, ("by:4", 249), (gau, 270))
    ke(38, 84, 84, ("f:props/room2-kv-hopnhac", 47), ("f:props/room2-robot-tit", 62), ("by:7", 76)); ke(236, 282, 84, ("by:8", 244), ("f:props/room2-choi-hiepsi", 265))
    for x in (110, 136, 184, 210):
        dan(im, "by:16", x, 46)
    ke(112, 208, 84, ("f:props/room2-choi-tau", 130), ("f:props/room2-mo-thubong", 176))
    for x, n in ((94, "gy:175"), (226, "gy:175")):          # bình hơi bơm bóng
        dan(im, n, x, 112, True)
    im = dem(im, [(90, 90, 120, 1.0, (.96, .90, .82)), (230, 90, 120, 1.0, (.96, .90, .82)), (160, 104, 90, .8, (.96, .90, .82)), (15, 94, 34, .8, (1.05, .98, .84)), (305, 94, 34, .8, (1.05, .98, .84)), (60, 164, 110, .85, (1.0, .92, .84)), (260, 164, 110, .85, (1.0, .92, .84)), (160, 170, 70, .8, (1.0, .92, .84))])
    den_sang(im, 134, 15, 305); luu(im, "dp-nen"); hong = {(0x3f, 0x78, 0xc8): (0xd0, 0x55, 0x8f, 255), (0x2a, 0x4f, 0x8a): (0x7a, 0x2a, 0x4f, 255)}
    mai, quay = quay_keo("fair-can", X1 - X0)
    for t in (mai, quay):
        p = t.load()
        for y in range(t.height):
            for x in range(t.width):
                if p[x, y][3]:
                    p[x, y] = hong.get(p[x, y][:3], p[x, y])
    luu(mai, "dp-mai"); o = Image.new("RGBA", (quay.width, 128)); o.alpha_composite(quay, (0, 128 - quay.height))
    for y in range(0, 128 - quay.height + 8):
        o.paste(quay.crop((0, 4, 8, 5)), (0, y)); o.paste(quay.crop((quay.width - 8, 4, quay.width, 5)), (quay.width - 8, y))
    luu(o, "dp-quay")
    # bong bóng: tờ Gemini vẽ đúng cỡ trò chơi nên chép nguyên từng điểm, chỉ đổi sắc cho đủ năm màu
    doc = lambda n: Image.open(RAW / f"cat/{n}.png").convert("RGBA")
    for i, m in enumerate(((0, 1, 1), (.12, .85, 1.02), (.58, .85, .98), (.36, .75, .82), (.92, .55, 1.02))):
        for n in ("bong-tron", "bong-no", "bong-xep"):
            luu(doi_mau_bong(doc(n), m), f"dp-{n[5:]}{i}")
    P = {"7": "27254c", "0": "d8dde0", "1": "848d9e", "8": "e8a33d", "9": "9a5a34", "3": "f75d51", "5": "e4252c", "6": "bc1a29"}      # phi tiêu Gemini dài bằng người, chấm lại cho vừa tay
    luu(cham(["...7...", "..707..", "..717..", "..717..", "..787..", "..797..", "..787..", ".77977.", "7357567", "7357567", "7357567", ".77.77."], P), "dp-tieu")
    luu(cham(["..7..", ".707.", ".787.", ".797.", "73756", "73756", ".7.7."], {**P, "6": "27254c"}), "dp-tieu-xa")
    for i, ai in enumerate(("phuc", "be", "leu", "girl", "tit", "ut")):
        dai_nguoi(f"dp-k{i}", ai, "", (.97, .92, .88))
    xem = im.copy(); xem.alpha_composite(mai, (X0, 20)); xem.alpha_composite(o, (X0, 24))
    for i in range(5):
        dan(xem, Image.open(OUT / f"dp-tron{i}.png"), 80 + i * 40, 60 + i * 17); dan(xem, Image.open(OUT / f"dp-no{i}.png"), 60 + i * 40, 130)
    dan(xem, Image.open(OUT / "dp-tieu.png"), 200, 146); dan(xem, Image.open(OUT / "dp-tieu-xa.png"), 180, 80)
    return xem


MAU_HC = {"k": "28264c", "g": "b3b8be", "w": "d8dde0", "m": "848d9e", "d": "5b627e", "r": "e5242c", "R": "f75e51", "x": "b91b29", "o": "fc8430", "t": "e85c28", "c": "fddcb1", "b": "e99a4b", "l": "f5b96a", "n": "cd713e", "u": "3591d1", "y": "ffd65c", "Y": "e0a032"}
VE_HC = ".kkkkkkkkk. kyyyyyYyyyk kyRRRyYyRyk .yRRRyyyRyk kyRRRyYyRyk kYYYYYYYYYk .kkkkkkkkk.".split()
def cham_hc(rows):
    im = Image.new("RGBA", (max(map(len, rows)), len(rows)))
    for y, r in enumerate(rows):
        for x, k in enumerate(r):
            if k != ".":
                im.putpixel((x, y), tuple(bytes.fromhex(MAU_HC[k])) + (255,))
    return im


def mai_sac(w, mau=((63, 120, 200), (42, 79, 138))):
    """mái sọc của xe hàng rong LimeZu (Street Food Cart 3) kéo rộng ra w điểm, sọc đỏ đổi sang mau (sáng, tối). mau None thì giữ đỏ"""
    m = hinh("e:xe:Street_Food_Cart_3").crop((0, 0, 44, 18)).copy(); P = m.load()
    if mau:
        for y in range(18):
            for x in range(44):
                r, g, b, a = P[x, y]
                if a and r > g * 1.35 and r > b * 1.15:
                    k = min(1, max(0, (r - 130) / 50)); P[x, y] = tuple(int(q + (p - q) * k) for p, q in zip(*mau)) + (255,)
    o = Image.new("RGBA", (w, 18)); o.paste(m.crop((0, 0, 12, 18)), (0, 0)); x = 12
    while x < w - 16:
        o.paste(m.crop((12, 0, 12 + min(8, w - 16 - x), 18)), (x, 0)); x += 8
    o.paste(m.crop((28, 0, 44, 18)), (w - 16, 0)); return o


MAU_CA = [("f58a2e", "d85a1e"), ("dc3a3e", "a8242e"), ("ffd24a", "d8962a")]          # cam, đỏ, vàng: cùng thứ tự loài trong Fair.cs
TO_CA = "..kkkkkkkk.. .kwqqqqqqwk. kwqaaaaaaqwk kwaak11a2awk kwaa1112aawk kwwaa1a2awwk kgwwwwwwwwgk .kwwwwwwggk. ..kwwwwggk.. ...kkkkkk...".split()
CHONG_TO = "..kkkkkkkk.. .kwqqqqqqwk. kwqggggggqwk kwwqqqqqqwwk kqwwwwwwwwqk kwqqqqqqqqgk kwwwwwwwwggk kqwwwwwwwwqk kwqqqqqqqqgk .kwwwwwwggk. ..kwwwwggk.. ...kkkkkk...".split()
TUI_CA = "...kkkk... ...kwgk... ...krrkrr. ..kwwggk.. .kwwwwggk. .kwaaaaak. kwaaaaaaak kaak11a2ak kaa1112aak kaaa1a2abk kwaaaaabbk .kkkkkkkk.".split()
VOT_NHO = "..kkkkk..... .kPPPPpk.... kPpwwwppk... kPwwwwqpk... kPwwwwqpk... kPwwwqqpk... kPpwqqppk... .kPppppkk... ..kkkkkbnk.. .......kbnk. ........kbnk .........kk.".split()
def cham_mau(rows, **mau):
    giu = dict(MAU_HC); MAU_HC.update({"a": "8fd4ee", "q": "c0cdd5", "P": "ff6aa9", "p": "e5327a", "w": "f2f1ed", "g": "d4dee0"}); MAU_HC.update(mau); im = cham_hc(rows); MAU_HC.clear(); MAU_HC.update(giu); return im


def vot_giay(rach, nhung=False):
    """vợt giấy nhìn từ trên: viền hồng hai nước, giấy bóng xám phía dưới phải, lỗ rách hình sao như vợt rách của Gemini. rach 0..3; nhung: đang nằm dưới nước, ngả xanh"""
    n = 28; im = Image.new("RGBA", (n, n)); P = im.load(); sao = {0: 0, 1: 2.6, 2: 5.2, 3: 9.2}[rach]; ox, oy = {1: (3.5, -2.5), 2: (1.5, -.5)}.get(rach, (0, 0))
    for y in range(n):
        for x in range(n):
            u, v = x - 13.5, y - 13.5; d = (u * u + v * v) ** .5; g = np.arctan2(v - oy, u - ox); e = ((u - ox) ** 2 + (v - oy) ** 2) ** .5; r = sao * (.72 + .28 * np.cos(g * 7 + rach))
            if d > 13.6:
                continue
            if d > 12.7:
                m, a = (40, 38, 76), 255
            elif d > 11.6:
                m, a = (255, 106, 169) if u + v < 5 else (229, 50, 122), 255
            elif d > 10.8:
                m, a = (229, 50, 122) if u + v < 9 else (178, 34, 96), 255
            elif e < r:
                continue
            else:
                m, a = (192, 205, 213) if sao and e < r + 1 else (212, 222, 224) if u + v > 8 or d > 10.1 and u + v < -6 else (242, 241, 237), 190
            if nhung:
                m, a = tuple(int(p * .5 + q * .5) for p, q in zip(m, (52, 150, 176))), 255 if a == 255 else 120
            P[x, y] = m + (a,)
    return im


def tach_gon(k):
    """chỉ lấy gợn nước của ô nước LimeZu, bỏ màu nền"""
    im = map21.pic(f"te:Props_Water_{k}").copy(); P = im.load(); nen = max(im.getcolors(999))[1]
    for y in range(im.height):
        for x in range(im.width):
            if sum(abs(a - b) for a, b in zip(P[x, y][:3], nen[:3])) < 10:
                P[x, y] = (0, 0, 0, 0)
            elif k != 3:
                P[x, y] = (104, 198, 208, 255)
    return im


def vong_nuoc(rx, ry):
    """vòng nước loang quanh vợt, đứt khúc"""
    im = Image.new("RGBA", (rx * 2 + 2, ry * 2 + 2)); P = im.load()
    for i in range(720):
        g = i * np.pi / 360
        if np.sin(g * 3 + rx) > -.55:
            P[int(round(rx + .5 + np.cos(g) * rx)), int(round(ry + .5 + np.sin(g) * ry))] = (176, 232, 236, 255)
    return im


@mg
def ca():
    """Vớt cá: hồ cá xây viền đá LimeZu đặt giữa công viên, mặt nước đúng toạ độ luật chơi (x 45..275, y 38..136) vì nhắm bằng chuột.
    vc-nen: công viên, sạp, bàn; vc-ho: hồ, tách riêng để người đứng bên kia hồ khuất sau thành hồ. Thêm -dem cho buổi tối"""
    W, H = 320, 180; im = Image.new("RGBA", (W, H), TOI); co(im); R = random.Random(33); T = "e:tp:"; X0, X1, Y0, Y1 = 45, 275, 42, 135
    for _ in range(50):
        x, y = R.choice((R.randrange(0, 40), R.randrange(280, 320))), R.randrange(20, 100)
        dan(im, T + "Flowers_" + str(R.randrange(1, 6)), x, y) if R.random() < .35 else dan(im, "e:vi:Villa_Yard_Props_" + R.choice("4589"), x, y)
    for y in list(range(16, 48, 16)) + list(range(96, H, 16)):                          # đường lát đá sau hồ với sân trước hồ
        for x in range(0, W, 16):
            im.paste(map21.STONE[(x // 16) % 2 + (y // 16) % 2 * 2], (x, y))
    P = im.load()
    for x in range(W):
        P[x, 47] = (84, 86, 106, 255); P[x, 96] = (112, 114, 130, 255)
    ho = Image.new("RGBA", im.size); o = lambda k: map21.ME / f"ME_Theme_Sorter_16x16/14_Swimming_Pool_Singles_16x16/ME_Singles_Swimming_Pool_16x16_Pool_{k}.png"; o = (lambda f: lambda k: Image.open(f(k)).convert("RGBA"))(o)
    for y in range(Y0, Y1, 16):                             # đáy hồ gạch xanh, sát vách sau với vách trái có bóng
        for x in range(X0, X1, 16):
            q = o(19 if x == X0 and y > Y0 else 20 if x == X0 else 21 if y == Y0 else 24); ho.paste(q.crop((0, 0, min(16, X1 - x), min(16, Y1 + 2 - y))), (x, y))
    for x in range(X0, X1, 16):
        ho.paste(o(9).crop((0, 8, min(16, X1 - x), 16)), (x, Y0))
    for x in range(X0, X1, 16):
        k = min(16, X1 - x); ho.alpha_composite(o(2).crop((0, 0, k, 16)), (x, Y0 - 16)); ho.alpha_composite(o(6).crop((0, 0, k, 16)), (x, Y1))
    for y in range(Y0, Y1, 16):
        k = min(16, Y1 - y); ho.alpha_composite(o(8).crop((0, 0, 16, k)), (X0 - 15, y)); ho.alpha_composite(o(4).crop((0, 0, 16, k)), (X1 - 1, y))
    for k, x, y in ((1, X0 - 15, Y0 - 16), (3, X1 - 1, Y0 - 16), (7, X0 - 15, Y1), (5, X1 - 1, Y1)):
        ho.paste(o(k), (x, y), o(k))
    cot = [y for y in range(H) if ho.getpixel((160, y))[3]]; day = cot[-1]; vai = mai_sac(X1 - X0 + 20, ((56, 170, 142), (28, 116, 104))).crop((0, 3, X1 - X0 + 20, 15))     # chân hồ quây vải sọc xanh lá như sạp cá ngoài phố
    nen_vai = Image.new("RGBA", ho.size); nen_vai.alpha_composite(vai, (X0 - 10, day)); D = nen_vai.load()
    for x in range(X0 - 10, X1 + 10):
        for y in range(day, day + 3):
            if D[x, y][3]:
                r, g, b, a = D[x, y]; D[x, y] = (int(r * .72), int(g * .72), int(b * .78), 255)
    nen_vai.alpha_composite(ho); ho = nen_vai
    la = map21.pic("te:Props_Water_13").copy(); L = la.load(); nen = max(la.getcolors(999))[1]          # hai lá sen nép trong góc hồ, gần như khỏi vướng chỗ cá bơi
    for y in range(la.height):
        for x in range(la.width):
            if L[x, y][2] > L[x, y][1] - 12:
                L[x, y] = (0, 0, 0, 0)
    la = la.crop(la.getbbox()); ho.alpha_composite(la, (47, 121)); ho.alpha_composite(la.transpose(Image.FLIP_LEFT_RIGHT), (261, 49))
    P = im.load()                                            # bóng chân hồ đổ xuống sân
    for x in range(X0 - 9, X1 + 12):
        for y in range(day + 12, day + 15):
            r, g, b, a = P[x, y]; P[x, y] = (int(r * .7), int(g * .7), int(b * .76), 255)
    # hai bên hồ
    dan(im, "f:fest/fair-balloon", 12, 60); dan(im, "f:fest/fair-can", 312, 60)
    tr = "e:ho:Umbrella_3"; dan(im, tr, 303, 112, True); ban = keo("e:gs:Table_1", 32); dan(im, ban, 303, 124, True)
    chong = cham_mau(CHONG_TO); dan(im, chong, 295, 115); dan(im, chong, 309, 114); dan(im, chong, 302, 118)
    dan(im, "e:tr:Bucket_2", 312, 138, True); dan(im, "e:tr:Fish_Bucket_3", 10, 88, True); dan(im, "e:tr:Pier_Crates_1", 25, 92, True)
    luu(ban, "vc-ban")
    for k, (a, b) in enumerate(MAU_CA):
        luu(cham_mau(TO_CA, **{"1": a, "2": b}), f"vc-to{k}"); luu(cham_mau(TUI_CA, **{"1": a, "2": b, "b": "6ab4de"}), f"vc-tui{k}")
    luu(cham_mau(TO_CA, **{"1": "8fd4ee", "2": "8fd4ee"}), "vc-to"); P = Image.open(OUT / "vc-to.png").convert("RGBA"); P.putpixel((4, 3), (0x8f, 0xd4, 0xee, 255)); luu(P, "vc-to")
    luu(cham_mau(VOT_NHO), "vc-vot-nho")
    for k in range(4):
        luu(vot_giay(k), f"vc-vot{k}"); luu(vot_giay(k, True), f"vc-vot-n{k}")
    for i, k in enumerate((3, 9, 5)):
        luu(tach_gon(k), f"vc-gon{i}")
    for i, (a, b) in enumerate(((14, 12), (18, 15), (22, 18))):
        luu(vong_nuoc(a, b), f"vc-vong{i}")
    luu(im, "vc-nen"); luu(ho, "vc-ho")
    den = [(160, 84, 170, 1.0, (1.03, .98, .88)), (70, 100, 90, .7, (1.03, .97, .85)), (250, 100, 90, .7, (1.03, .97, .85)), (12, 50, 50, .95, (1.05, .96, .82)), (308, 50, 50, .95, (1.05, .96, .82)), (18, 146, 64, .9, (1.03, .95, .80)), (304, 146, 64, .9, (1.03, .95, .80)), (160, 165, 110, .85, (1.02, .95, .82))]
    for goc, ten in ((im, "vc-nen"), (ho, "vc-ho")):
        t = dem(goc, den); t.putalpha(goc.getchannel("A")); luu(t, ten + "-dem")
    ra = im.copy(); ra.alpha_composite(ho); ra.alpha_composite(vot_giay(0), (100, 70)); ra.alpha_composite(vot_giay(1), (135, 70)); ra.alpha_composite(vot_giay(2, True), (170, 70)); ra.alpha_composite(vot_giay(3), (205, 70))
    for i in range(3):
        dan(ra, f"f:props/mg/vc-to{i}", 70 + i * 14, 145); dan(ra, f"f:props/mg/vc-tui{i}", 120 + i * 12, 145); dan(ra, f"f:props/mg/vc-vong{i}", 80 + i * 50, 125); dan(ra, f"f:props/mg/vc-gon{i}", 80 + i * 50, 66)
    dan(ra, "f:props/mg/vc-to", 170, 145); dan(ra, "f:props/mg/vc-vot-nho", 190, 145); return ra


# hình dùng chung cho mấy trò: vé với bảng ở hội chợ, đồ lặt vặt trong trò Nhảy trend, Năn nỉ
@mg
def do_chung():
    X = "e:xe:"
    for ten, h in (("hc-ve", cham_hc(VE_HC)), ("hc-bang", hinh(X + "Street_Food_Sign_2")), ("nt-may-quay", hinh("tv:6")), ("nn-hop", hinh("e:gs:Table_2").crop((7, 13, 18, 20))), ("nn-ban", hinh(X + "Street_Food_Table_2")), ("nn-xe", xe_dung("", 1))):
        luu(h, ten)
    return h


MAU_GA = {"K": "3a3a50", "R": "e1272b", "D": "b01a26", "G": "f37925", "g": "367d5f", "O": "febf35", "o": "254c51", "L": "f5593a"}
CANH_LEN = "...KK..... ..KLRK.... KKKRLRK... KLRKRRLK.. .KRLRRRRK. KKRRLRRRK. KLRRRRRRDK .KKRRRRDK. ...KDDDDK. ....KKKK..".split()
CANH_XOE = "....KKKKK. .KKKRLRRDK KLLRRRRRDK KRRLRRRRDK .KDRRLRRDK KRRRRRRDK. .KKDRDRDK. ...KKKKK..".split()
LONG_1 = "....kk ..kLRk .kRRxk kRxxk. .kkk..".split()
LONG_2 = ".kk... kGLk.. kRGLk. .kxRGk ..kkk.".split()
THOC = ["....y..yn.... ..yoyyoyyo.y. .oyynyyoynyo. y.oyyoyyyoyon ..ynyoynyoyn. .y..nyoyo..y. .....n...o...",
        "............. ....y..yo.... .o.ynyyoy..o. ...yyoynyoy.. ..y.ynyoyn..o ....n.yo..... .............",
        "............. .....y....... ..o...yo..... .....yn..y... ...y....o.... ......o...... ............."]
def boi_ga(co_ga):
    """bội tre úp 20x17: nan ngang ba điểm một hàng, nan dọc so le, chừa mắt lỗ. co_ga: trong bội đang nhốt một con gà mái"""
    rong = [4, 6, 7, 8, 8, 9, 9, 9, 9, 10, 10, 10, 10, 10, 10, 10, 9]; im = Image.new("RGBA", (20, 17)); P = im.load(); h = lambda s: tuple(bytes.fromhex(s)) + (255,)
    MAI = {(9, 6): "e8d9c0", (10, 6): "e1272b", (11, 6): "e1272b", (10, 7): "e8d9c0", (11, 7): "f7efe0", (12, 7): "febf35"}
    for y, r in enumerate(rong):
        for x in range(10 - r, 10 + r):
            vien = x in (10 - r, 9 + r) or y in (0, 16) or y < 16 and abs(x - 9.5) > (rong[y - 1] if y else 0)
            if vien:
                m = "28264c"
            elif y in (1, 15):
                m = "f4c17e" if x < 13 else "dc9a5d"
            elif y % 3 == 2:
                m = "f4c17e" if (x + y) % 5 and x < 14 else "dc9a5d"
            elif (x + y // 3 * 2) % 4 < 2:
                m = "dc9a5d" if x < 14 else "bd7a4a"
            else:
                m = "5e3b36"
                if co_ga and 5 <= x <= 13 and 6 <= y <= 13:
                    m = MAI.get((x, y), "e1272b" if x > 9 and y < 8 else "f7efe0" if y < 12 else "d8c4a8")
            P[x, y] = h(m)
    for x in range(8, 12):                                   # miệng bội trên nóc
        P[x, 1] = h("5e3b36")
    return im


@mg
def ga():
    """Bắt gà sổng: sân đất cạnh chợ. Phía sau là dãy tiệm với hàng rong, phía trước là hàng rào gỗ có người dựa coi. Giữa là sân trống cho mình rượt gà, bội với ghế với xe do game vẽ.
    bg-nen: sân, dãy tiệm; bg-hang: xe hàng (người bán đứng phía sau); bg-rao: hàng rào trước. Thêm -dem cho buổi tối. Chỗ chân đứng trong sân: y 50..155"""
    W, H = 320, 180; T = "e:tp:"; R = random.Random(41); im = Image.new("RGBA", (W, H), (188, 150, 102, 255)); P = im.load(); TE = lambda k, n: hinh(f"e:te:Props_{k}_{n}")
    b = {k: map21.doi_mau(v, {(170, 143, 90): (188, 150, 102), (161, 125, 80): (172, 134, 88)}) for k, v in map21.CO_DAT["nau"][2].items()}
    for _ in range(420):                                     # đất nện: lốm đốm từng vệt ngắn
        x, y, k = R.randrange(W), R.randrange(52, H), R.choice(((172, 134, 88), (178, 140, 93), (200, 163, 114), (200, 163, 114)))
        for i in range(R.randrange(1, 5)):
            if x + i < W:
                P[x + i, y] = k + (255,)
    for x, y, r in ((70, 96, 46), (214, 120, 60), (150, 74, 40), (286, 84, 36)):      # mấy khoảng đất nhẵn, sáng hơn vì người ta đi hoài
        for j in range(-r // 3, r // 3 + 1):
            for i in range(-r, r + 1):
                q = (i / r) ** 2 + (j * 3 / r) ** 2
                if q < 1 and 52 <= y + j < H and 0 <= x + i < W and (q < .8 or (i + j) % 2) and P[x + i, y + j][:3] == (188, 150, 102):
                    P[x + i, y + j] = (200, 163, 114, 255)
    for x in range(0, W, 16):                                # lề đá trước dãy hàng
        for y in (32, 48 - 12):
            im.paste(map21.STONE[(x // 16) % 2 + (y // 16) % 2 * 2], (x, y))
    for x in range(W):
        P[x, 51] = (112, 114, 130, 255); P[x, 52] = (84, 86, 106, 255); P[x, 53] = (156, 114, 78, 255)
        if x % 3:
            P[x, 54] = (172, 134, 88, 255)
    for x in range(0, W, 16):                                # cỏ dưới chân rào
        im.paste(b["N"], (x, 158)); im.paste(b["full"], (x, 174))
    for n, x, y in ((10, 6, 74), (11, 312, 104), (10, 150, 160), (11, 8, 130), (10, 262, 66), (10, 300, 152), (11, 92, 158)):
        dan(im, TE("Grass", n), x, y)
    for _ in range(26):                                      # đá cuội, chùm cỏ dại
        dan(im, TE("Dirt", R.choice((2, 5, 6, 7, 8, 9, 7, 8, 9))), R.randrange(6, 314), R.randrange(62, 156))
    # dãy tiệm phía sau
    x = -10
    for k in ("Shutter_2", "Building_1_Door_1", "Shutter_1", "Building_1_Door_2", "Shutter_5", "Building_1_Door_1", "Shutter_3"):
        h = hinh("e:gs:" + k); im.alpha_composite(h.crop((max(0, -x), 0, h.width, h.height)), (max(0, x), 37 - h.height)) if 37 - h.height >= 0 else im.alpha_composite(h.crop((max(0, -x), h.height - 37, h.width, h.height)), (max(0, x), 0)); x += h.width
    for h, x, y in ((T + "Pot_3", 100, 42), (T + "Pot_4", 250, 42), ("e:gs:Box_9", 196, 45), ("e:tr:Pier_Crates_1", 4, 46), (T + "Small_Full_Trash_Can", 316, 46)):
        dan(im, h, x, y, True)
    qu = Image.new("RGBA", im.size)
    for h, x, y in (("e:xe:Fruit_Flowers_Cart_3", 34, 52), ("e:xe:Street_Food_Cart_4", 84, 51), ("e:xe:Fruit_Flowers_Cart_4", 176, 54), ("e:xe:Street_Food_Cart_2", 226, 51), ("e:xe:Street_Food_Cart_6", 292, 51)):
        dan(qu, h, x, y)
    trong, mai = boi_ga(False), boi_ga(True)                   # hàng gà: hai cái bội nhốt gà mái, một chồng bội không
    dan(qu, mai, 122, 52); dan(qu, mai, 144, 53)
    ra = Image.new("RGBA", im.size)                          # rào gỗ, chừa một khúc làm cổng
    dan(ra, map21.rao_ngang("go", 9), 72, 170); dan(ra, map21.rao_ngang("go", 9), 248, 170)
    for h, x in (("e:vu:Bush_18", 160),):
        q = hinh(h); dan(ra, q, x, 182)
    luu(trong, "bg-boi"); luu(mai, "bg-boi-ga"); luu(hinh("f:props/ghe-dau"), "bg-ghe")
    luu(xe_dung("-wave", 0), "bg-xe"); goc = Image.open(ROOT / "art/final/anim/ga-nho/f5.png").convert("RGBA")
    giu = dict(MAU_HC); MAU_HC.update(MAU_GA)
    for i, (canh, cx, cy) in enumerate(((CANH_LEN, 3, 4), (CANH_XOE, 2, 9))):      # gà vỗ cánh: thân gà nhỏ, chồng cánh giơ lên rồi xoè ra
        o = Image.new("RGBA", (23, 21)); o.alpha_composite(goc, (2, 21 - goc.height)); o.alpha_composite(cham_hc(canh), (cx, cy)); luu(o, f"bg-ga-bay{i}")
    luu(cham_hc(LONG_1), "bg-long0"); luu(cham_hc(LONG_2), "bg-long1"); MAU_HC.clear(); MAU_HC.update(giu)
    for i, k in enumerate(THOC):
        luu(cham_hc(k.split()), f"bg-thoc{i}")
    o = goc.copy(); Q = o.load(); bb = o.getbbox()            # gà bị cột: hai vòng dây quanh cánh, một vòng ở chân
    for x in range(bb[0], bb[2]):
        for y in range(bb[1], bb[3]):
            r, g, bl, a = Q[x, y]
            if a and r > 150 and g < 60 and y in (bb[3] - 6, bb[3] - 8):
                Q[x, y] = (244, 193, 126, 255) if x % 3 else (189, 122, 74, 255)
    luu(o, "bg-ga-cot"); luu(im, "bg-nen"); luu(qu, "bg-hang"); luu(ra, "bg-rao")
    den = [(84, 40, 74, 1.0, (1.05, .96, .82)), (226, 40, 74, 1.0, (1.05, .96, .82)), (292, 40, 60, .9, (1.05, .95, .84)), (34, 44, 60, .85, (1.04, .96, .84)), (160, 44, 60, .8, (1.04, .96, .84)), (160, 104, 190, .78, (1.0, .97, .88)), (40, 140, 90, .55, (1.02, .95, .82)), (280, 140, 90, .55, (1.02, .95, .82))]
    for h, ten in ((im, "bg-nen"), (qu, "bg-hang"), (ra, "bg-rao")):
        t = dem(h, den); t.putalpha(h.getchannel("A")); luu(t, ten + "-dem")
    x = im.copy(); x.alpha_composite(qu); x.alpha_composite(ra)
    for i, k in enumerate(("bg-boi", "bg-boi-ga", "bg-ghe", "bg-xe", "bg-ga-bay0", "bg-ga-bay1", "bg-ga-cot", "bg-long0", "bg-long1", "bg-thoc0", "bg-thoc1", "bg-thoc2")):
        dan(x, Image.open(OUT / (k + ".png")).convert("RGBA"), 26 + i * 25, 100 + i % 2 * 24)
    dan(x, "f:anim/shipper-walk-side/f0", 60, 140); dan(x, "f:anim/ga-nho/f5", 85, 140); return x


MAU_GACH = {"k": "272443", "1": "f08a5c", "2": "ea7047", "3": "d14f37", "4": "b03432", "5": "80232b", "v": "d8c0a0", "V": "a88c78", "p": "d88a80", "Y": "f8d239", "y": "f2b22b", "o": "ed931e", "w": "ffe9a0", "g": "a9adc0", "m": "7c8098", "d": "4a4c62", "D": "36374c", "n": "e6a95c", "N": "b0743c", "x": "a8a498"}
MOC = "...kk... ..kmdk.. .kkkkkk. kYyyyyok kYykkyok kYyykyok kYkyyyok kYykkyok kooooook .kkkkkk. ...km... ...kmk.. ....kmk. .kk..kmk kmk..kmk .kmkkmk. ..kmmk.. ...kk...".split()
XO_VUA = "......kk. .....knk. .kkkkNkk. kgxxgxxgk kmgxxxgmk kdmmmmmdk kddmmdddk kDddddDDk .kDddDDk. .kDDDDDk. ..kkkkk..".split()
GACH_VO = [".....kkkk....... ..kkk2113kk..... .k21k3344k2kk... k21334k44k113k.. k3344kkkk3344kk. .k44k2113k44k21k p.kkk33344kkk34k .p.p.kkkkk.p.kkp".split(), "...kkk....... ..k213kkkk... .k2334k113k.. .kk44k33344k. k213kkk444kk. k3344k2kkk.p. .kkkkk34k.p.. .p.p..kkp....".split()]
CUC = [".kkkk. k2113k k3344k k3344k .kkkk.".split(), ".kkk. k213k k344k .kkk.".split(), ".kk. k23k .kk.".split()]
NON_TRUOC = "....kkkkkkkk.... ..kkYYwwYYyykk.. .kYywYYYYyyyook. .kYywyYYyyyyook. kYyywyYYyyyyoook kYyyyyyyyyyyoook kwYYYYYYYYYYYyok koooooooooooooDk .kkkkkkkkkkkkkk.".split()
NON_SAU = "....kkkkkkkk.... ..kkYYwwYYyykk.. .kYywYYYYyyyook. .kYywyYYyyyyook. kYyywyYYyyyyoook kYyyyyyyyyyyoook kYyyyyyyyyyyoook kooooooooooooook .kkkkkkkkkkkkkk.".split()
NON_NGANG = "...kkkkkkk...... .kkYYwwYyykk.... kYywYYYYyyook... kYywyYYyyyyook.. kYywyYYyyyyook.. kYyyyyyyyyyyook. kYyyyyyyyyyyyyok kooowYYYYYYYYYYk .kkkkkkkkkkkkkk.".split()
def cham_xg(rows, **mau):
    giu = dict(MAU_HC); MAU_HC.update(MAU_GACH); MAU_HC.update(mau); im = cham_hc(rows); MAU_HC.clear(); MAU_HC.update(giu); return im


def lop_gach(w):
    """một lớp gạch: mặt trước cao 7 điểm (hai hàng gạch so le, mạch vữa), mặt trên sâu 6 điểm. Game cắt lấy đúng khúc cần"""
    C = lambda k: tuple(bytes.fromhex(MAU_GACH[k])) + (255,); R = random.Random(8); t, m = Image.new("RGBA", (w, 7)), Image.new("RGBA", (w, 6)); T, P = t.load(), m.load()
    for h, y0, lech in ((0, 0, 0), (1, 3, 4)):
        for x in range(w):
            o = (x + lech) % 8; vien = (x + lech) // 8; R.seed(vien * 7 + h * 3); dam = R.random() < .3
            for j in range(3):
                T[x, y0 + j] = C("V") if o == 7 else C("v") if j == 2 and h == 0 else C(("3", "4", "4")[j] if dam else ("2", "3", "4")[j])
    for x in range(w):
        T[x, 6] = C("5")
    for y in range(6):
        for x in range(w):
            o = (x + (y // 3) * 4) % 8; P[x, y] = C("v") if o == 7 or y % 3 == 2 else C("1" if (x + y * 3) % 11 else "2")
    return t, m


def ke_gach(w=24):
    """kệ gạch trên giá gỗ, nhìn thẳng 3/4 như đồ LimeZu"""
    t, m = lop_gach(w); o = Image.new("RGBA", (w + 2, 25)); d = ImageDraw.Draw(o); C = lambda k: tuple(bytes.fromhex(MAU_GACH[k])) + (255,)
    d.rectangle((0, 0, w + 1, 21), C("k")); o.paste(m, (1, 1)); o.paste(t, (1, 7)); o.paste(t.transpose(Image.FLIP_LEFT_RIGHT), (1, 14)); d.rectangle((0, 21, w + 1, 23), C("n")); d.line((0, 23, w + 1, 23), C("N")); d.line((0, 21, w + 1, 21), C("k"))
    for x in (0, w // 2 - 1, w - 2):
        d.rectangle((x, 22, x + 3, 24), C("k")); d.rectangle((x + 1, 22, x + 2, 23), C("N"))
    return o


def khung_cau(dai, doc=False):
    """giàn thép vàng của cần cẩu tháp: hai thanh biên với thanh chéo, 12 điểm bề rộng. Màu lấy từ xe xúc LimeZu"""
    C = lambda k: tuple(bytes.fromhex(MAU_GACH[k])) + (255,); o = Image.new("RGBA", (dai, 13)); P = o.load()
    for x in range(dai):
        k = x % 18; v = 3 + (k if k < 9 else 17 - k) * 6 // 8            # thanh chéo chữ V
        for y in (v - 1, v, v + 1):
            if 2 < y < 10:
                P[x, y] = C("o") if y == v else C("k")
    for x in range(dai):
        for y, k in ((0, "k"), (1, "Y"), (2, "y"), (3, "k"), (9, "k"), (10, "y"), (11, "o"), (12, "k")):
            P[x, y] = C(k)
        if x % 18 in (8, 9):
            for y in (1, 2, 10, 11):
                P[x, y] = C("o")
    return o.transpose(Image.ROTATE_90) if doc else o


def tho_non(ai, ten, mau=None):
    """thợ đội nón bảo hộ: chụp nón lên từng khung của người có sẵn. Mỗi hướng một dải 10 khung 16x28: 0-3 bước đi, 4-9 đứng thở"""
    for huong, non in (("down", NON_TRUOC), ("up", NON_SAU), ("side", NON_NGANG)):
        o = Image.new("RGBA", (160, 28)); non = cham_xg(non, **(mau or {})); duoi = "" if huong == "up" else "-" + huong
        for i in range(10):
            f = hinh_nguyen(f"anim/{ai}-{'walk' if i < 4 else 'idle'}{duoi}/f{i if i < 4 else i - 4}"); y = 28 - f.height; dinh = y + f.getbbox()[1]
            k = Image.new("RGBA", (16, 28)); k.alpha_composite(f, ((16 - f.width) // 2, y)); P = k.load()
            for x in range(16):                               # tóc bồng ra ngoài nón thì bỏ
                for j in range(dinh, dinh + 6):
                    P[x, j] = (0, 0, 0, 0)
            k.alpha_composite(non, (0, max(0, dinh - 1))); o.paste(k, (i * 16, 0))
        luu(o, f"xg-{ten}-{huong}")


def hinh_nguyen(k):
    return Image.open(ROOT / "art/final" / (k + ".png")).convert("RGBA")


PHO_XG = ("m2-q-com", "m2-shop-3", "m2-q-pho", "m2-shop-7", "m2-shop-12", "m2-q-tea")
@mg
def gach():
    """Xếp gạch: công trường nhìn 3/4, cao hơn khung hình 64 điểm vì camera leo theo chồng gạch. Hàng 214 là chân chồng gạch (BASE của luật).
    xg-nen: phố, đất, móng; xg-san: rào lưới, nhà đang xây, cần cẩu, đồ công trường (khách ngoài phố nằm giữa hai lớp). Thêm -dem cho buổi tối"""
    W, H = 320, 244; R = random.Random(23); im = Image.new("RGBA", (W, H), (188, 150, 102, 255)); w = "e:wo:"; T = "e:tp:"
    P = im.load()
    for _ in range(620):                                     # đất công trường
        x, y, k = R.randrange(W), R.randrange(80, H), R.choice(((172, 134, 88), (178, 140, 93), (200, 163, 114), (200, 163, 114)))
        for i in range(R.randrange(1, 5)):
            if x + i < W:
                P[x + i, y] = k + (255,)
    for x, y, r in ((160, 226, 80), (250, 170, 44), (150, 128, 50), (40, 226, 40)):
        for j in range(-r // 3, r // 3 + 1):
            for i in range(-r, r + 1):
                q = (i / r) ** 2 + (j * 3 / r) ** 2
                if q < 1 and 86 <= y + j < H and 0 <= x + i < W and (q < .8 or (i + j) % 2) and P[x + i, y + j][:3] == (188, 150, 102):
                    P[x + i, y + j] = (200, 163, 114, 255)
    for x in range(0, W, 16):                                # phố phía sau: vỉa hè, mặt đường, vỉa hè bên mình
        im.paste(o_duong("sidewalk-grey"), (x, 32)); im.paste(o_duong(f"road-{x // 16 * 7 % 4}"), (x, 46)); im.paste(o_duong("road-center-b" if x // 16 % 2 else "road-0"), (x, 56)); im.paste(o_duong("sidewalk-grey"), (x, 72))
    for x in range(W):
        P[x, 46] = P[x, 71] = (84, 86, 106, 255); P[x, 45] = P[x, 72] = (208, 208, 212, 255); P[x, 88] = (150, 112, 74, 255)
    x = -6
    for k in PHO_XG:
        h = hinh("f:buildings/" + k); dan(im, h, x + h.width / 2, 40); x += h.width
    for h, x, y in ((T + "Electric_Pole_1", 118, 45), (T + "Pot_3", 60, 44), (T + "Small_Full_Trash_Can", 206, 44)):
        dan(im, h, x, y)
    for k, x, y in (("Props_6", 226, 216), ("Props_5", 136, 160), ("Props_7", 190, 118), ("Props_2", 128, 100), ("Props_4", 224, 220), ("Props_4", 108, 232), ("Props_3", 176, 146)):
        dan(im, w + k, x, y)
    d = ImageDraw.Draw(im)
    # móng bê tông dưới chồng gạch, sắt chờ hai đầu
    d.rectangle((112, 200, 207, 226), (39, 36, 67)); d.rectangle((113, 201, 206, 218), (157, 163, 183)); d.rectangle((113, 201, 206, 201), (196, 200, 214)); d.rectangle((113, 219, 206, 225), (108, 110, 133)); d.line((113, 219, 206, 219), (39, 36, 67)); d.line((113, 225, 206, 225), (86, 89, 114))
    for _ in range(40):
        x, y = R.randrange(114, 204), R.randrange(202, 217); d.line((x, y, x + R.randrange(0, 3), y), R.choice(((139, 145, 168), (172, 178, 196))))
    sa = Image.new("RGBA", im.size)
    for i in range(20):                                      # rào lưới đỏ quanh công trường, cổng ở giữa
        dan(sa, w + ("Fence_1_5", "Fence_1_6", "Fence_1_2")[i % 3], i * 16 + 8, 90)
    sa.paste((0, 0, 0, 0), (144, 50, 192, 92)); dan(sa, w + "Door_1_2", 168, 90)
    cot = khung_cau(190, True); dan(sa, cot, 226, 164)          # thân cần cẩu tháp, đế bê tông
    d = ImageDraw.Draw(sa); d.rectangle((212, 158, 240, 172), (39, 36, 67)); d.rectangle((213, 159, 239, 165), (157, 163, 183)); d.rectangle((213, 167, 239, 171), (108, 110, 133)); sa.alpha_composite(cot.crop((0, 170, 13, 190)), (220, 143))
    dan(sa, T + "Container_House_1", 284, 140); dan(sa, w + "Portable_Toilet_2", 128, 128)
    dan(sa, w + "Building_Skeleton_2", 58, 204)
    dan(sa, w + "Light_Tower_1", 256, 206)
    for k, x, y in (("Stacked_Material_3", 118, 188), ("Stacked_Material_5", 197, 190), ("Tool_Box_2", 98, 214), ("Cone_1", 216, 230)):
        dan(sa, w + k, x, y)
    ke, dong = ke_gach(), cham_xg(GACH_VO[0]); [(d.rectangle((x + 10, y - 5, x + 16, y + 1), (31, 26, 36, 70)), dan(sa, ke, x, y)) for x, y in ((26, 224), (56, 230))]
    xo = cham_xg(XO_VUA); dan(sa, T + "Barrel_1", 76, 214)
    # đồ rời cho game vẽ
    t, m = lop_gach(96); luu(t, "xg-lop"); luu(m, "xg-mat"); luu(cham_xg(MOC), "xg-moc"); luu(xo, "xg-xo"); luu(khung_cau(320), "xg-can")
    for i in range(2):
        luu(cham_xg(GACH_VO[i]), f"xg-vo{i}")
    for i in range(3):
        luu(cham_xg(CUC[i]), f"xg-cuc{i}")
    n = hinh(w + "Scissor_Lifter_2"); luu(n.crop((0, 0, 46, 35)), "xg-gio"); luu(n.crop((0, 40, 46, 71)), "xg-de"); luu(n.crop((4, 37, 42, 51)), "xg-cheo"); luu(hinh(w + "Shovel_1"), "xg-xeng")
    luu(hinh("e:xe:Car_Right_3"), "xg-oto0"); luu(hinh("e:xe:Car_Left_8"), "xg-oto1")
    tho_non("ped-uncle", "cai", {"Y": "f4f4f8", "y": "dfe2ea", "o": "a9b0c4", "w": "ffffff"}); tho_non("ped-man", "tho0"); tho_non("ped-chunam", "tho1"); tho_non("ped-dinga", "tho2")
    luu(im, "xg-nen"); luu(sa, "xg-san")
    den = [(160, 170, 190, 1.0, (1.02, .97, .86)), (160, 110, 130, .8, (1.0, .97, .88)), (270, 160, 80, .9, (1.03, .97, .86)), (60, 130, 90, .8, (1.02, .96, .84)), (50, 226, 70, .8, (1.02, .95, .82)), (60, 40, 60, .8, (1.05, .95, .8)), (220, 40, 70, .8, (1.05, .95, .8))]
    for h, ten in ((im, "xg-nen"), (sa, "xg-san")):
        t = dem(h, den); t.putalpha(h.getchannel("A")); luu(t, ten + "-dem")
    x = im.copy(); x.alpha_composite(sa); L = lambda k: Image.open(OUT / (k + ".png")).convert("RGBA")
    for i in range(6):
        for u in range(65):
            for v in range(7):
                x.putpixel((128 + u, 207 - i * 7 + v), L("xg-lop").getpixel((u, v))) if v or 1 else None
        if i == 5:
            x.paste(L("xg-mat").crop((0, 0, 65, 6)), (128, 166))
    dan(x, L("xg-de"), 280, 242); dan(x, L("xg-gio"), 280, 223); dan(x, L("xg-moc"), 160, 140)
    for i, k in enumerate(("xg-cai-down", "xg-tho0-side", "xg-tho1-up", "xg-tho2-side", "xg-tho0-down")):
        dan(x, L(k).crop((16 * i, 0, 16 * i + 16, 28)), 130 + i * 18, 242)
    dan(x, xo, 222, 242); dan(x, dong, 240, 242); dan(x, L("xg-can"), 160, 42); return x


DD_W, DD_H, DD_NHA, DD_DUONG, DD_LE = 846, 216, 68, 80, 188     # dãy phố 66B: rộng, cao; chân nhà; mép đường trên, mép đường dưới
def khung_dai(ten, fw, sel, cao=None):
    """rút mấy khung của một tờ hoạt ảnh ngoài trời thành dải ngang, cắt chung một khung bao: trả về (dải, bề rộng một khung)"""
    im = Image.open(map21.AN / (ten + "_16x16.png")).convert("RGBA"); fr = [im.crop((i * fw, 0, i * fw + fw, cao or im.height)) for i in sel]
    b = [f.getbbox() for f in fr]; b = (min(q[0] for q in b), min(q[1] for q in b), max(q[2] for q in b), max(q[3] for q in b)); w = b[2] - b[0]; o = Image.new("RGBA", (w * len(fr), b[3] - b[1]))
    for i, f in enumerate(fr):
        o.paste(f.crop(b), (i * w, 0))
    return o, w


def khung_san_khau(rong, cao):
    """giàn đèn sân khấu hạ thấp chân cho vừa tầm nhìn: giữ xà trên với bóng đèn, bớt khúc cột ở giữa. rong: "Small" hay "Big" """
    a = Image.open(map21.TS / f"21_Beach_Singles_16x16/21_Beach_16x16_Example_{rong}_Stage_Structure.png").convert("RGBA"); a = a.crop(a.getbbox()); o = Image.new("RGBA", (a.width, cao))
    o.paste(a.crop((0, 0, a.width, 44)), (0, 0)); o.paste(a.crop((0, a.height - cao + 44, a.width, a.height)), (0, 44)); return o


@mg
def dam_dong():
    """Len qua đám đông 66B: cả con hẻm nhìn 3/4, dài hơn một màn. Trên là dãy nhà có quán, một sân khấu nhỏ, một góc quay phim; dưới là mặt đường; cuối hẻm là sân nhà 66B.
    dd-nen: điểm (x, y) của hình là (2x, 2y - 60) trong toạ độ chơi. Đồ chắn đường, người, máy quay là hình rời, game xếp theo khe ngẫu nhiên"""
    B = "e:bi:21_Beach_16x16_"; P = "e:tp:"; X = "e:xe:"; ghe = "f:props/ghe-dau"; R = random.Random(66)
    im = Image.new("RGBA", (DD_W, DD_H), TOI); le, bn, bs = o_duong("sidewalk-grey"), o_duong("edge-s"), o_duong("edge-n"); A = [o_duong(f"road-{i}") for i in range(4)]
    for x in range(0, DD_W, 16):
        for y in range(DD_DUONG - 80, DD_DUONG, 16):
            im.paste(le, (x, y))
        for y in range(DD_DUONG, DD_LE, 16):
            im.paste(R.choice(A), (x, y))
        im.paste(bn, (x, DD_DUONG - 16)); im.paste(le, (x, DD_LE + 12)); im.paste(bs, (x, DD_LE))
    # ---- sân nhà 66B cuối hẻm: lát đá, rào sắt bên trái chừa lối vô y 116..146
    for x in range(740, DD_W, 16):
        for y in range(84, DD_H, 16):
            im.paste(map21.STONE[(x // 16) % 2 + (y // 16) % 2 * 2], (x, y))
    # ---- dãy nhà trên
    nha = lambda ten, x, day=DD_NHA: im.alpha_composite((h := hinh("f:buildings/" + ten)).crop((0, max(0, h.height - day), h.width, h.height)), (x, max(0, day - h.height)))
    for ten, x in (("m1-hai-1", 0), ("m2-q-pho", 96), ("m5-pho-16", 176), ("m2-q-tea", 256), ("m2-q-com", 474), ("m1-lau-14", 664)):
        nha(ten, x)
    # sân khấu nhỏ x 338..472
    st = hinh(B + "Example_Small_Stage_2"); dan(im, st.crop((0, 0, st.width, st.height)), 409, 66); dan(im, khung_san_khau("Small", 66), 405, 66)
    for k, x, y in (("Music_Box", 352, 74), ("Music_Box", 462, 74), ("Stage_Tool_1", 384, 73)):
        dan(im, B + k, x, y)
    # góc quay phim x 556..662: phông xanh, đèn softbox, biển quảng cáo
    for i in range(6):
        for j in range(4):
            im.paste(map21.STONE[i % 2 + j % 2 * 2], (560 + i * 16, j * 16))
    dan(im, P + "Billboard_6", 609, 46); dan(im, X + "Ice_Cream_Truck_1", 604, 66)
    dan(im, "tv:8", 652, 74); dan(im, "tv:9", 562, 74)
    # đồ trên lề
    xe = xe_dung
    for h, x, y in ((xe("", 1), 14, 77), (xe("-wave", 1), 30, 77), (xe("-dien", 1), 46, 77), (P + "Pot_3", 74, 76), (ghe, 124, 77), (X + "Street_Food_Table_2", 138, 78), (ghe, 152, 77), (P + "Small_Closed_Trash_Can", 172, 76),
                    (X + "Street_Food_Sign_1", 186, 76), (P + "Pot_4", 250, 76), (ghe, 268, 77), (X + "Street_Food_Table_4", 282, 78), (ghe, 296, 77), (P + "Hydrant_1", 336, 77), (ghe, 486, 77), (X + "Street_Food_Table_7", 500, 78), (ghe, 514, 77),
                    (xe("-exciter", 3), 678, 77), (xe("-wave", 3), 696, 77), (P + "Pot_4", 736, 76)):
        dan(im, h, x, y, True)
    for x in (84, 254, 474, 660):
        dan(im, P + "Street_Lamp_5", x, 78, True)
    # mặt đường: nắp cống, rác lặt vặt
    for h, x, y in ((P + "Manhole_1", 60, 150), (P + "Manhole_5", 176, 104), (P + "Manhole_1", 372, 164), (P + "Manhole_5", 500, 120), (P + "Manhole_1", 590, 176), (P + "Paper_Trash", 146, 160), (P + "Paper_Trash", 446, 112), (P + "Milk_Trash_1", 286, 136), (P + "Paper_Trash", 676, 168)):
        dan(im, h, x, y)
    # lề dưới: bồn bông, băng ghế quay lưng
    for i, x in enumerate(range(24, 736, 58)):
        dan(im, P + ("Flower_Bush_1", "Hydrant_1", "Flower_Bush_2", "Pot_4")[i % 4], x, 211, True)
    # ---- nhà 66B
    nha("m1-hai-3", 744, 122); rx, ry = map21.RAO["trang"]          # rào trắng dọc bên trái, chừa lối vô
    for y0, n in ((67, 3), (148, 5)):
        for i in range(n):
            o = map21.tile(rx, ry + 1); im.alpha_composite(o.crop((0, 0, 16, min(16, DD_H - y0 - i * 16))), (735, y0 + i * 16))
    for h, x, y in ((P + "Pot_3", 757, 129), (P + "Pot_4", 806, 129), (ghe, 772, 176), (X + "Street_Food_Table_9", 786, 177), (X + "Street_Food_Table_2", 801, 177), (ghe, 816, 176), (P + "Flower_Bush_1", 830, 142), (B + "Music_Box", 834, 206)):
        dan(im, h, x, y, True)
    luu(im, "dd-nen")
    # ---- đồ rời
    for i, (m, h) in enumerate((("", 1), ("-wave", 1), ("-dien", 1), ("-exciter", 1))):
        luu(xe(m, h), f"dd-xe{i}")
    for i, k in enumerate((4, 7, 9)):
        luu(hinh(X + f"Street_Food_Table_{k}"), f"dd-ban{i}")
    for t, k in (("thung", "e:gs:Box_1"), ("rao", B + "Stage_Barrier_1"), ("loa", B + "Music_Box"), ("bien", P + "Traffic_Barrier_4"), ("non", P + "Cone_3"), ("hop", "e:gs:Box_1"), ("qt", "tv:1"), ("qp", "tv:2"), ("ql", "tv:5"), ("qx", "tv:6")):
        luu(hinh(k), "dd-" + t)
    ghi_kho = {}
    for t, ten, fw, sel in (("dj", "Beach_Concert_DJ", 48, range(12)), ("ca1", "Beach_Concert_Singer", 16, range(6)), ("ca2", "Beach_Concert_Singer_2", 16, range(6)), ("dan", "Subway_Busker_1", 32, range(12)), ("trong", "Subway_Busker_3", 16, range(12)), ("bay", "Drone_4_Flying", 48, range(20, 23))):
        o, w = khung_dai(ten, fw, sel, 26 if t == "bay" else None); luu(o, "dd-" + t); ghi_kho[t] = w
    o, w = khung_dai("Beach_Stage_Laser_Machine", 128, range(20)); luu(o, "dd-laser"); ghi_kho["laser"] = w; print(ghi_kho); return im


CC_CHAN, CC_NHA = 132, 74                                        # chân dãy nhà; mép trái nhà thứ nhất
CC_O = [(28, 57), (84, 57), (28, 109), (84, 109)]                # bốn ô cháy của một căn: giữa ô, bậu cửa, tính trong hình nhà
@mg
def chua_chay():
    """Chữa cháy (buổi diễn tập): sân trạm cứu hỏa bên trái có xe chữa cháy đậu, hai căn nhà lầu bên phải, trước mặt là vỉa hè với đường.
    cc-nen: nền 320x180. cc-den: phần tường bị khói ám và ô cửa cháy đen, trong suốt ở chỗ không ám. cc-linh: lính cứu hỏa 24 khung x (đứng, đi), thứ tự phải, lên, trái, xuống"""
    P = "e:tp:"; R = random.Random(10); im = Image.new("RGBA", (320, 180), TOI); le, bn = o_duong("sidewalk-grey"), o_duong("edge-s"); A = [o_duong(f"road-{i}") for i in range(4)]
    for x in range(0, 320, 16):
        for y in range(132, 180, 16):
            im.paste(R.choice(A), (x, y))
        im.paste(le, (x, CC_CHAN - 16)); im.paste(le, (x, CC_CHAN - 4)); im.paste(bn, (x, CC_CHAN - 2))
    tr = hinh("e:fs:Building"); tr = tr.crop((0, 0, tr.width, 197)); im.alpha_composite(tr.crop((tr.width - 3 - CC_NHA, 197 - CC_CHAN, tr.width - 3, 197)), (0, 0))
    nha = [hinh("f:buildings/m5-cu-14"), hinh("f:buildings/m5-cu-8")]; phai = hinh("f:buildings/m5-pho-24")
    im.alpha_composite(phai.crop((0, 0, 320 - CC_NHA - 224, phai.height)), (CC_NHA + 224, CC_CHAN - phai.height))
    for i, h in enumerate(nha):
        im.alpha_composite(h, (CC_NHA + i * 112, CC_CHAN - h.height))
    for h, x, y in ((P + "Pot_3", 130, 137), (P + "Pot_3", 242, 137), (P + "Manhole_1", 196, 172), (P + "Manhole_5", 100, 170), ("e:fs:Fire_Hydrant", 186, 143)):
        dan(im, h, x, y, "Manhole" not in h)
    for k, x, y in (("Big_Bubble_3_Vers_2", 152, 168), ("Big_Bubble_2_Vers_2", 232, 160), ("Big_Bubble_1_Vers_2", 262, 172)):          # vũng nước trên đường
        dan(im, "e:fs:Fire_" + k, x, y)
    luu(im, "cc-nen")
    # khói ám: tối dần quanh ô cửa, bốc lên trên; kính trong ô thì đen hẳn
    d = Image.new("RGBA", im.size); D, N0 = d.load(), im.load(); B = ((0, 8, 2, 10), (12, 4, 14, 6), (3, 11, 1, 9), (15, 7, 13, 5))
    for i, h in enumerate(nha):
        for cx, cy in CC_O:
            X, Y = CC_NHA + i * 112 + cx, CC_CHAN - h.height + cy
            for y in range(max(0, Y - 44), Y + 6):
                for x in range(X - 27, X + 28):
                    ex, ey = (x - X) / 27, (y - (Y - 16)) / (26 if y < Y - 16 else 21); v = 1 - (ex * ex + ey * ey) ** .5
                    if v <= 0 or v * 2.4 < B[y % 4][x % 4] / 16:
                        continue
                    p = N0[x, y]; kinh = p[2] > p[0] + 22 and p[2] > 110 and v > .04; k = .2 if kinh else .42 if v * 2.4 - .5 > B[x % 4][y % 4] / 16 else .62
                    D[x, y] = (int(p[0] * k + 8), int(p[1] * k + 6), int(p[2] * k + 10), 255)
    luu(d, "cc-den")
    luu(hinh("e:fs:Fire_Truck_Ladder_1_Right"), "cc-xe"); luu(hinh(P + "Cone_3"), "cc-non"); luu(hinh("e:fs:Tube_Mouth"), "cc-voi")
    o, w = khung_dai("Fire_Hydrant_Water_Jet_Modular_Top_Part", 48, range(4), 32); luu(o, "cc-toe"); print(w)
    b = Image.open(N.MI.parents[1] / "2_Characters/Character_Generator/Bodies/16x16/Body_02.png").convert("RGBA"); e = Image.open(N.MI.parents[1] / "2_Characters/Character_Generator/Eyes/16x16/Eyes_01.png").convert("RGBA")
    a = Image.open(map21.ME.parent / "Modern_Exteriors_16x16/Character_Generator_Addons_16x16/Outfit_Firefighter_16x16.png").convert("RGBA"); k = (0, 32, 384, 96); l = b.crop(k); l.alpha_composite(e.crop(k)); l.alpha_composite(a.crop(k)); luu(l, "cc-linh")
    x = im.copy(); x.alpha_composite(d); return x


@mg
def nhay():
    """Nhảy theo trend: sân khấu gỗ trên bãi biển. Mặt gỗ x 24..200, y 67..145; giàn đèn trước sân khấu; màn LED mũi tên treo trong hai trụ giàn bên phải (lòng màn x 234..304).
    nt-nen: nền; nt-bien: tám khung sóng của khúc trên; nt-man: khung màn mũi tên; nt-mui: bốn hướng x (sáng, tắt, hụt); nt-mua-<ai>: dáng nhảy 16x32
    (0 đứng, 1 vung tay ngang, 2 giơ hai tay, 3 đấm tới, 4 nhún gối, 5 quay lưng giơ tay, 6 7 bước tại chỗ, 8 bước ngang, 9 quay lưng)"""
    W, H, BO, TREN = 320, 180, 40, 72; B, T = "e:bi:", "e:tp:"
    bien = Image.open(map21.ME / "Animated_16x16/Animated_Terrains_16x16/Sea_Water_Tileset_Basic_16x16.png").convert("RGBA"); da = [Image.open(map21.AN / f"Beach_Floating_Rock_{k}_16x16.png").convert("RGBA") for k in (10, 8)]
    san = hinh(B + "Example_Big_Stage_1"); go = Image.new("RGBA", (san.width, 78)); go.paste(san.crop((0, 0, san.width, 48)), (0, 0)); go.paste(san.crop((0, 64, san.width, 94)), (0, 48))
    tru = hinh(B + "Stage_Structure_Left").crop((0, 0, 14, 136)); dam = lambda k: hinh(B + k)

    def tru_cao(cao):                                     # cắt trụ giàn cho vừa: bỏ bớt mắt giàn ở giữa
        o = Image.new("RGBA", (14, cao)); o.paste(tru.crop((0, 0, 14, cao - 24)), (0, 0)); o.paste(tru.crop((0, 112, 14, 136)), (0, cao - 24)); return o

    def ve(f):
        im = Image.new("RGBA", (W, H), TOI); r = random.Random(9)
        for y in range(0, H, 16):
            for x in range(0, W, 16):
                im.paste(map21.CAT_DAC, (x, y))
        for x in range(0, W, 16):
            i, fx = x // 16 % 2, f * 64
            for y in range(BO - 48, BO, 16):
                q = bien.crop((fx + 16 + i * 16, 16 + (y // 16 % 2) * 16, fx + 32 + i * 16, 32 + (y // 16 % 2) * 16)); im.alpha_composite(q, (x, max(0, y)), (0, max(0, -y)))
            im.alpha_composite(map21.nhat(bien.crop((fx + 16 + i * 16, 48, fx + 32 + i * 16, 64))), (x, BO))
        for x, y, k in ((44, 45, 0), (186, 43, 1), (212, 40, 0)):
            q = da[k]; n = q.width // 8; dan(im, q.crop((f * n, 0, f * n + n, q.height)), x, y)
        dan(im, "f:props/m3-palm-1", 8, 86); dan(im, "f:props/m3-palm-1", 211, 82); dan(im, "f:props/m3-palm-1", 300, 74)
        im.alpha_composite(go, (24, 67))
        for x in (10, 200):
            q = tru_cao(100); im.alpha_composite(q, (x, 12))
        for i in range(11):                               # giàn ngang với bốn đèn rọi
            k = {2: "Stage_Structure_Spotlight_Modular_Left_1", 4: "Stage_Structure_Spotlight_Modular_Left_2", 6: "Stage_Structure_Spotlight_Modular_Right_1", 8: "Stage_Structure_Spotlight_Modular_Right_2"}.get(i, f"Stage_Structure_Middle_Modular_{i % 2 + 1}")
            im.alpha_composite(dam(k), (24 + i * 16, 14))
        for h, x, y in (("Yellow_Big_Starfish", 18, 168), ("Pink_Shell_1_Vers_1", 212, 170), ("Purple_Small_Starfish", 206, 122), ("Gold_Shell_1_Vers_1", 6, 128), ("Brown_Shell_2_Vers_1", 12, 150)):
            dan(im, B + h, x, y)
        return im
    F = [ve(f) for f in range(8)]; luu(F[0], "nt-nen"); s = Image.new("RGBA", (W, TREN * 8))
    for f in range(8):
        s.paste(F[f].crop((0, 0, W, TREN)), (0, f * TREN))
    luu(s, "nt-bien")
    m = Image.new("RGBA", (102, 172)); d = Image.new("RGBA", (74, 164), (24, 22, 34, 255)); m.paste(d, (14, 0))      # màn LED: lòng màn tối, vách làn, chấm bóng đèn
    P = m.load()
    for y in range(164):
        for x in range(14, 88):
            if x in (14, 15, 86, 87) or y in (162, 163):
                P[x, y] = (62, 60, 82, 255) if x in (14, 87) or y == 163 else (38, 36, 52, 255)
            elif (x - 16) % 17 == 16 and x < 84:
                P[x, y] = (46, 44, 62, 255)
            elif (x + y) % 2 == 0 and x % 2 == 0:
                P[x, y] = (30, 28, 42, 255)
    for x in (0, 88):
        q = Image.new("RGBA", (14, 172)); q.paste(tru.crop((0, 0, 14, 112)), (0, 0)); q.paste(tru.crop((0, 76, 14, 136)), (0, 112)); m.alpha_composite(q, (x, 0))
    luu(m, "nt-man")
    mui = Image.new("RGBA", (48, 36)); MAU = ((224, 74, 74), (54, 178, 160), (240, 200, 92), (238, 140, 56))      # trái, xuống, lên, phải: biển báo LimeZu đổi màu mặt biển
    for i, n in enumerate((3, 2, 4, 1)):
        q = hinh(T + f"Traffic_Light_New_Front_Sign_{n}"); a = np.asarray(q.crop((0, q.height - 12, 12, q.height))).astype(int); l = a[..., :3].sum(-1); xanh = (a[..., 2] > a[..., 0] + 60) & (a[..., 2] > 150); trang = l > 660; trang[[0, 1, -2, -1]] = False; trang[:, [0, 1, -2, -1]] = False
        for j in range(3):
            o = a.copy(); o[xanh, :3] = (MAU[i], (52, 50, 70), (92, 48, 60))[j]; o[trang, :3] = ((58, 40, 40) if i == 2 else (255, 255, 255), (128, 126, 150), (176, 96, 100))[j]
            if j == 1:
                k = ~xanh & ~trang; o[k, :3] = o[k, :3] * .7
            mui.paste(Image.fromarray(o.clip(0, 255).astype(np.uint8)), (i * 12, j * 12))
    luu(mui, "nt-mui")
    from types import SimpleNamespace; ns = {"__file__": str(ROOT / "art/src/make_guests_v20.py")}; ma = (ROOT / "art/src/make_guests_v20.py").read_text(encoding="utf-8")      # chỉ lấy mấy hàm với bảng công thức, không chạy phần ghi file
    exec(ma.split("\ndef save_set(")[0], ns); exec(ma[ma.index("\nNEW = {"):ma.index('\n(OUT / "anim/gs")')], ns); V = SimpleNamespace(**ns); NG = {**V.OLD, **V.NEW}
    sp = {"__file__": str(ROOT / "art/src/make_shipper_limezu.py")}; exec((ROOT / "art/src/make_shipper_limezu.py").read_text(encoding="utf-8").split("\ndef save(name")[0], sp)
    DANG = ((1, 18), (14, 3), (11, 7), (14, 21), (1, 18), (14, 9), (2, 19), (2, 22), (2, 1), (1, 6))

    def dang(lay):
        k = []
        for i, (h, c) in enumerate(DANG):
            q = lay(h, c)
            if i == 4:                                    # nhún gối: đầu với vai hạ xuống ba điểm, chân giữ nguyên
                o = Image.new("RGBA", q.size); o.paste(q.crop((0, 24, 16, 32)), (0, 24)); t = q.crop((0, 0, 16, 25)); o.alpha_composite(t, (0, 3)); q = o
            k.append(q)
        day = k[0].getbbox()[3]; o = Image.new("RGBA", (160, 32))
        for i, q in enumerate(k):
            o.paste(q.crop((0, 0, 16, day)), (i * 16, 32 - day))
        return o
    for ten in ("my", "duy", "thao", "long", "girl", "man", "coba", "uncle", "chimai", "phuc", "rau"):
        sh = V.sheet(*NG[ten]); luu(dang(lambda h, c: V.cell(sh, h, c)), "nt-mua-" + ten)
    d = ROOT / "art/final/anim/shipper-nhay"; d.mkdir(exist_ok=True); o = dang(lambda h, c: sp["recolor"](sp["raw"](h, c)))
    for i in range(10):
        o.crop((i * 16, 0, i * 16 + 16, 32)).save(d / f"f{i}.png")
    dj = Image.open(map21.AN / "Beach_Concert_DJ_16x16.png").convert("RGBA"); luu(dj, "nt-dj"); luu(hinh(B + "Big_Loudspeaker_Sand").crop((0, 0, 31, 38)), "nt-loa"); luu(hinh(B + "Stage_Barrier_2_Sand"), "nt-rao")
    luu(Image.open(map21.AN / "Beach_Stage_Laser_Machine_16x16.png").convert("RGBA"), "nt-laze"); luu(Image.open(map21.AN / "Beach_Stage_Fog_Machine_Fog_Only_Loop_16x16.png").convert("RGBA"), "nt-suong"); luu(hinh(B + "Stage_Tool_3"), "nt-may-khoi")
    im = F[0].copy(); im.alpha_composite(m, (220, 0)); im.alpha_composite(mui, (240, 20)); im.alpha_composite(o, (24, 100)); im.alpha_composite(dang(lambda h, c: V.cell(sh, h, c)), (24, 140)); return im


def trat_tu():
    """trật tự đô thị đi bộ sang phải (hàng 0) và đứng (hàng 1), 6 khung mỗi hàng: cùng bộ đồ với people/police-stand (make_cops_workers_limezu.py)"""
    G = N.MI.parents[1] / "2_Characters/Character_Generator"; o = Image.new("RGBA", (96, 64)); H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
    lum = lambda c: .3 * c[0] + .59 * c[1] + .11 * c[2]; ao, quan = [H("f6efc4"), H("dcd29a"), H("b0a670")], [H("4f7a48"), H("3d6038"), H("2c4528")]; non = [H("fafafa"), H("dcdce6"), H("b4b4c4")]
    lop = [Image.open(G / f).convert("RGBA") for f in ("Bodies/16x16/Body_04.png", "Eyes/16x16/Eyes_01.png", "Outfits/16x16/Outfit_09_01.png", "Hairstyles/16x16/Hairstyle_02_05.png", "Accessories/16x16/Accessory_06_Policeman_Hat_01.png")]
    for hang, y0 in enumerate((64, 32)):
        for i in range(6):
            for k, l in enumerate(lop):
                f = l.crop((i * 16, y0, i * 16 + 16, y0 + 32)); q = f.load()
                for vung, tong in (((0, 27), ao), ((27, 32), quan)) if k == 2 else ():
                    ds = [(x, y) for y in range(*vung) for x in range(16) if q[x, y][3] and lum(q[x, y]) > 80]; v = [lum(q[d]) for d in ds] or [0]
                    for d, g in zip(ds, v):
                        t = (g - min(v)) / max(1, max(v) - min(v)); q[d] = tong[0] if t > .66 else tong[1] if t > .33 else tong[2]
                if k == 4:
                    for y in range(32):
                        for x in range(16):
                            c = q[x, y][:3]
                            if not q[x, y][3] or c == (58, 58, 80):
                                continue
                            q[x, y] = (0, 0, 0, 0) if y >= 17 else H("ffe066") if c == (235, 228, 242) else H("d8a030") if c in ((186, 210, 224), (164, 187, 213)) else H("3d6038") if y >= 15 else non[0] if c == (108, 110, 133) else non[1] if c in ((86, 89, 114), (139, 139, 171)) else non[2]
                o.alpha_composite(f, (i * 16, hang * 32))
    return o


BP_LE, BP_NHA = 141, 70                                          # mép vỉa hè; chân dãy nhà
@mg
def ban_pizza():
    """Bán pizza ven đường: dãy tiệm, vỉa hè rộng, lòng đường ở dưới. bp-nen: nền 320x180. bp-xe0: xe ba gác pizza đang mở quầy, bp-xe1: kéo cửa xuống (lúc dọn hàng). bp-tt: trật tự đô thị"""
    P, X = "e:tp:", "e:xe:"; R = random.Random(4); im = Image.new("RGBA", (320, 180), TOI); le, bn = o_duong("sidewalk-grey"), o_duong("edge-s"); A = [o_duong(f"road-{i}") for i in range(4)]
    for x in range(0, 320, 16):
        for y in range(BP_LE - 80, BP_LE - 16, 16):
            im.paste(le, (x, y))
        im.paste(bn, (x, BP_LE - 16))
        for y in range(BP_LE, 180, 16):
            im.paste(R.choice(A), (x, y))
    for ten, x, thua in (("m2-q-pho", -26, 11), ("m2-q-cake", 54, 0), ("m2-q-flower", 166, 8), ("m2-q-tea", 246, 11)):
        h = hinh("f:buildings/" + ten); y = BP_NHA + thua - h.height; im.alpha_composite(h.crop((max(0, -x), max(0, -y), min(h.width, 320 - x), h.height)), (max(0, x), max(0, y)))
    for h, x, y in ((P + "Street_Lamp_5", 171, 84), (P + "Street_Lamp_5", 8, 84), (P + "Small_Closed_Trash_Can", 184, 82), (X + "Street_Food_Table_6", 276, 96)):
        dan(im, h, x, y, True)
    for h, x, y in ((P + "Manhole_1", 70, 160), (P + "Manhole_5", 236, 156), (P + "Pizza_Trash", 186, 122), (P + "Paper_Trash", 24, 136)):
        dan(im, h, x, y)
    luu(im, "bp-nen")
    bien = hinh(X + "Pizza_Tuk_Tuk_1"); than = hinh(X + "Pizza_Tuk_Tuk_3"); a, b = bien.load(), than.load(); d = bien.height - than.height; B = Image.new("RGBA", bien.size)
    for y in range(44):                                          # cái bánh pizza trên nóc: chỗ khác nhau giữa xe có biển với xe không biển
        for x in range(56):
            if a[x, y][3] and (y < d or a[x, y] != b[x, y - d]):
                B.putpixel((x, y), a[x, y])
    B = B.crop(B.getbbox()); print("bien", B.size)
    for i, k in enumerate((3, 4)):                               # hạ bánh thấp xuống nóc xe cho khỏi đụng bảng trên đầu màn
        t = hinh(X + f"Pizza_Tuk_Tuk_{k}"); o = Image.new("RGBA", (96, 77)); o.alpha_composite(t, (0, 77 - t.height)); o.alpha_composite(B, (8, 0)); luu(o, f"bp-xe{i}")
    h = Image.new("RGBA", (13, 6), INK); h.paste((224, 168, 122, 255), (1, 1, 12, 3)); h.paste((190, 122, 84, 255), (1, 3, 12, 5)); h.putpixel((6, 3), (214, 62, 72, 255)); h.putpixel((5, 3), (214, 62, 72, 255)); luu(h, "bp-hop")
    h = hinh("f:props/mini/pizza-few").copy(); h.paste((137, 150, 161, 255), (1, 2, h.width - 1, 19)); luu(h, "bp-ban")      # bàn trống khi bán hết: lấp màu mặt bàn lên chỗ để hộp
    luu(trat_tu(), "bp-tt")
    x = im.copy(); dan(x, "f:props/mg/bp-xe0", 95, 98); dan(x, "f:props/mini/pizza-many", 140, 105); dan(x, "f:props/mg/bp-tt", 250, 160); return x


@mg
def nan_ni():
    """Năn nỉ mua pizza: sân trước nhà bốn người khách, mỗi người một chỗ. Chân nhà y 86, cửa ở giữa x 150, bảng gỗ của game che y dưới 14 và từ 116 trở xuống, chân dung che x dưới 90 từ y 81.
    nn-nen0..3: chị Hạnh (sân có đồ con nít), chị Vy (khu nhà phố), Tú (dãy trọ), chú Ba (sân kiểng); nn-cua: cánh cửa mở dần (8 khung 16x35);
    nn-khach0..3: người mở cửa 16x32, sáu khung một nhóm: 0 nhìn thẳng, 6 nhìn qua phải, 12 đi vô, 18 cầm điện thoại, 24 giơ hai tay, 25 chỉ tay, 26 đi ra"""
    W, H, G, P, V, U = 320, 180, 86, "e:tp:", "e:vi:Villa_Yard_", "e:vu:"; gach, he = map21.M.block_set(304, 672)["full"], o_duong("sidewalk-grey")
    tim, xanh, do, den, vang, hong = (rut_mai(hinh(f"f:buildings/m1-nha-{k}"), 76) for k in (6, 12, 10, 8, 11, 0))

    def nen(o, san):
        im = Image.new("RGBA", (W, H), TOI); co(im)
        for x in range(0, W, 16):
            for y in range(G - 16, H, 16):
                if san(x, y):
                    im.alpha_composite(o, (x, y))
        return im

    def vien(im, x, y, w, h):                                 # khoảng cỏ có bó đá, lộ mép trái với mép dưới
        for j in range(0, h, 16):
            for i in range(0, w, 16):
                im.alpha_composite(map21.LAWN[2]["SW" if i == 0 and j + 16 >= h else "W" if i == 0 else "S" if j + 16 >= h else "full"], (x + i, y + j))

    def dat(im, h, x):                                        # căn nhà với bóng chân tường
        im.alpha_composite(h, (max(0, x), G - h.height), (max(0, -x), 0)); p = im.load()
        for i in range(max(0, x), min(W, x + h.width)):
            for y in range(G, G + 3):
                q = p[i, y]; p[i, y] = (int(q[0] * .78), int(q[1] * .76), int(q[2] * .84), 255)

    def bay(im, ds):
        for h, x, y in ds:
            dan(im, h, x, y, True)
    ra = []; sau = lambda im, k, y: [dan(im, P + f"Tree_{k[i % 2]}", 218 + i * 24, y) for i in range(5)]
    im = nen(gach, lambda x, y: x < 208 or y >= 102); vien(im, 208, 38, 112, 64); sau(im, "34", 46)      # chị Hạnh: sân cỏ bên hông phơi đồ em bé, hố cát, thú nhún
    im.alpha_composite(map21.rao_ngang("trang", 8, "goc", "noi"), (206, 40)); dat(im, vang, 13); dat(im, tim, 109)
    dan(im, V + "Toy_Sand_Box_2", 290, 101); bay(im, ((P + "Hanging_Clothes_7", 240, 76), (P + "Hanging_Clothes_5", 298, 76), (V + "Toy_Rocking_8", 226, 98), (P + "Pot_3", 128, 91))); ra.append(im)
    im = nen(he, lambda x, y: True)                          # chị Vy: dãy nhà phố ngăn nắp, bồn hoa, đèn đường
    for h, x in ((hong, 13), (xanh, 109), (vang, 205), (tim, 301)):
        dat(im, h, x)
    bay(im, ((P + "Flower_Bush_1", 184, 95), (P + "Flower_Bush_1", 281, 95), (P + "Street_Lamp_5", 208, 97), (U + "Bush_Potted_7", 312, 92), (U + "Bush_Potted_7", 130, 92), (P + "Mailbox_1", 118, 98))); ra.append(im)
    im = nen(gach, lambda x, y: True)                        # Tú: dãy phòng trọ giống nhau, xe dựng trước cửa, dây phơi
    for x in (13, 109, 205, 301):
        dat(im, do, x)
    for h, x, y in (("Paper_Trash", 238, 112), ("Red_Can_Trash", 262, 113)):
        dan(im, P + h, x, y)
    bay(im, ((xe_dung("-wave", 3), 178, 94), (xe_dung("", 3), 194, 95), (P + "Hanging_Clothes_6", 290, 93), (P + "Small_Full_Trash_Can", 222, 93), (xe_dung("-dien", 1), 126, 95))); ra.append(im)
    im = nen(gach, lambda x, y: x < 208 or y >= 102); vien(im, 208, 38, 112, 64); sau(im, "56", 42)      # chú Ba: sân kiểng, cây lớn có bóng mát
    im.alpha_composite(map21.rao_ngang("trang", 8, "goc", "noi"), (206, 38)); dat(im, do, 13); dat(im, den, 109); dan(im, P + "Tree_14", 296, 90)
    bay(im, ((U + "Bush_Potted_7", 256, 80), (U + "Bush_Potted_9", 242, 82), (U + "Bush_Potted_4", 228, 86), (U + "Bush_Potted_8", 214, 91), (U + "Flowers_Shelf_1", 184, 93), (U + "Bush_Potted_6", 128, 91))); ra.append(im)
    for i, im in enumerate(ra):
        dan(im, P + "Tree_5", 2, 82); luu(im, f"nn-nen{i}")
    c = Image.open(map21.AN / "Condo_Door_4.png").convert("RGBA"); luu(c.crop((0, 0, 128, c.height)), "nn-cua")
    ns = {"__file__": str(ROOT / "art/src/make_guests_v20.py")}; exec((ROOT / "art/src/make_guests_v20.py").read_text(encoding="utf-8").split("\ndef save_set(")[0], ns); cell = ns["cell"]
    AI = ((2, 1, "08_01", "09_07", ()), (2, 1, "10_05", "09_04", ()), (2, 1, "20_03", "17_07", ()), (2, 1, "10_01", "02_05", ("15_Glasses_01",)))      # khớp chân dung từng người
    KH = [(1, 18 + i) for i in range(6)] + [(1, i) for i in range(6)] + [(2, 6 + i) for i in range(6)] + [(6, 3 + i) for i in range(6)] + [(11, 7), (14, 21)] + [(2, 18 + i) for i in range(6)]
    for i, v in enumerate(AI):
        sh = ns["sheet"](*v); day = cell(sh, 1, 18).getbbox()[3]; o = Image.new("RGBA", (16 * len(KH), 32))
        for k, (h, q) in enumerate(KH):
            o.paste(cell(sh, h, q).crop((0, 0, 16, day)), (k * 16, 32 - day))
        luu(o, f"nn-khach{i}")
    to = Image.new("RGBA", (640, 360))
    for i, im in enumerate(ra):
        to.paste(im, (i % 2 * 320, i // 2 * 180)); to.alpha_composite(Image.open(OUT / f"nn-khach{i}.png").crop((0, 0, 320, 32)), (i % 2 * 320, i // 2 * 180 + 130))
    to.alpha_composite(Image.open(OUT / "nn-cua.png"), (0, 325)); return to


def hem_dem(im):
    """bản đêm của một đoạn dãy nhà: tô tối sẵn, đèn hiên với ô kính sáng vàng, bảng hiệu tiệm còn sáng. Chỗ cửa kính tính theo góc trái, chân từng căn"""
    A, kinh, bang = [], [], []; am = (1.08, .94, .72)
    for ten, x, d in im.info["nha"]:
        if "-nha-" in ten:
            A += [(x + 41, d - 34, 50, .95, am), (x + 73, d - 16, 40, .7, am)]; kinh += [(x + 9, d - 33, x + 23, d - 21), (x + 59, d - 34, x + 87, d - 21)]
        elif ten == "m2-shop-9":
            A += [(x + 48, d - 26, 66, 1, am)]; kinh += [(x + 6, d - 26, x + 42, d - 13), (x + 66, d - 26, x + 100, d - 13)]; bang += [(x + 16, d - 56, x + 91, d - 34)]
        elif "-q-" in ten:
            A += [(x + 40, d - 26, 62, 1, am)]; kinh += [(x + 14, d - 40, x + 32, d - 10), (x + 38, d - 44, x + 78, d - 10)]; k = 7 if ten == "m2-q-pizza" else 0; bang += [(x + 1, d - 64 + k, x + 47, d - 42 + k)]
        else:
            A += [(x + 44, d - 30, 44, .7, am)]; kinh += [(x + 38, d - 44, x + 78, d - 12)]                 # nhà lầu chỉ thò một mẩu ở mép màn
    o = dem(im, A, (.42, .42, .64))
    for v in kinh:
        kinh_sang(o, im, v)
    for x0, y0, x1, y1 in bang:
        x0, x1 = max(0, x0), min(im.width, x1); sang = Image.blend(o.crop((x0, y0, x1, y1)), im.crop((x0, y0, x1, y1)), .85); nen = {q for _, q in im.crop((x0, y0 - 8, x1, y0)).getcolors(999)} | {q for _, q in im.crop((max(0, x0 - 6), y0, max(1, x0), y1)).getcolors(999)}
        lo = Image.new("L", sang.size); lo.putdata([0 if q in nen and q != INK else 255 for q in im.crop((x0, y0, x1, y1)).getdata()]); o.paste(sang, (x0, y0), lo)      # mái với vách quanh bảng hiệu vẫn tối
    return o


def ghi(ten, **k):
    p = OUT / "mg.json"; j = json.loads(p.read_text(encoding="utf-8")) if p.exists() else {}; j[ten] = k; p.write_text(json.dumps(j, ensure_ascii=False), encoding="utf-8")


if __name__ == "__main__":
    for ten in sys.argv[1:] or list(MG):
        MG[ten]()
