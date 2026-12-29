"""Bản 2.1.1: hình mới cho các trò chơi phụ ở bản giờ thật (MgMoi.cs và các file Mg*.cs). Ghép toàn bộ từ LimeZu Modern Interiors / Exteriors (bắt buộc credit), không vẽ tay.
Nền 1x, game phóng 2 lần. Ra: art/final/props/mg/*.png, mg.json.  Luật chơi, toạ độ chơi nằm trong file C# của từng trò, ở đây chỉ có hình.
Chạy:  python -X utf8 art/src/make_mg_v22.py [tên trò...]   rồi  python -X utf8 art/work/v21/sync.py"""
import json
import random
import sys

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


def lat_tuong(im, cot, hang, x0, x1, y, cao=32):
    """lát tường từ x0 tới x1, đỉnh ở y. cao > 32 thì chèn thêm thân tường"""
    t = tuong_o(cot, hang); seq = list(range(0, 18)) + [17] * (cao - 32) + list(range(18, 32)); T, P = t.load(), im.load()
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


def ghi(ten, **k):
    p = OUT / "mg.json"; j = json.loads(p.read_text(encoding="utf-8")) if p.exists() else {}; j[ten] = k; p.write_text(json.dumps(j, ensure_ascii=False), encoding="utf-8")


if __name__ == "__main__":
    for ten in sys.argv[1:] or list(MG):
        MG[ten]()
