"""Đồ lễ hội bản 2.1.1. Chạy:  python -X utf8 art/src/make_le_v22.py   rồi  python -X utf8 art/work/v21/sync.py
- chậu Tết, cọc lồng đèn, đèn cá chép, mâm ngũ quả, dưa hấu, bánh tét, trống, con gà trùm khăn ren: Gemini vẽ (Nano Banana, 2026-12-29) đúng lưới điểm ảnh,
  chép nguyên từng điểm, không thu nhỏ (raw/lan-gemini-v22/*.png)
- hành lang chung cư đêm Noel, chiếu giao thừa, đèn cầy, sân thượng ban đêm: ghép và đổi màu từ LimeZu (bắt buộc credit)
- câu đối: dải giấy đỏ với chữ PHÚC, LỘC chấm tay
Ra: art/final/fest/*.png, art/final/props/le/*.png, mấy món trưng phòng (props/room2-*) và icon của chúng"""
import ast
import json
from pathlib import Path

import numpy as np
from PIL import Image

import make_nha_v22 as M
from make_lan_v22 import C, gom, luoi

ROOT = Path(__file__).resolve().parents[2]
RAW, FEST, LE = ROOT / "art/raw/lan-gemini-v22", ROOT / "art/final/fest", ROOT / "art/final/props/le"
LE.mkdir(exist_ok=True)
XM = "15_Christmas_Singles_Shadowless"; M.BO["xm"] = XM


def bo_lem(a):
    """điểm ở mép còn ám nền hồng tím: đổi sang màu của điểm kế bên không bị ám (kế bên cũng ám hết thì bỏ)"""
    a = a.copy(); r, g, b, m = (a[..., i].astype(int) for i in range(4)); n = a.shape[0]
    am = (m > 0) & (r > g + 60) & (b > g + 45) & (b > 90) & (np.abs(r - b) < 90)
    for y, x in zip(*np.where(am)):
        ke = [a[j, i] for j, i in ((y, x - 1), (y, x + 1), (y - 1, x), (y + 1, x)) if 0 <= j < n and 0 <= i < n and m[j, i] and not am[j, i]]
        a[y, x] = ke[0] if ke else 0
    return a, int(am.sum())


def to(ten, n, o=2, sua=True, tol=20):
    """tờ hình n x n điểm chia o x o ô -> các hình đã cắt sát"""
    a = luoi(RAW / ten, n); lem = 0
    if sua:
        a, lem = bo_lem(a)
    im, mau = gom(a, tol); k = n // o; r = []
    for j in range(o):
        for i in range(o):
            f = im.crop((i * k, j * k, i * k + k, j * k + k)); f = sach(f); r.append(f.crop(f.getbbox()))
    print(ten, mau, "màu, sửa", lem, "điểm lem", [f.size for f in r]); return r


def sach(f):
    """bỏ vài điểm rời nằm ngoài hình chính (dấu của Gemini ở góc)"""
    a = np.asarray(f).copy(); m = a[..., 3] > 0; h, w = m.shape; nh = np.zeros((h, w), int); k = 0; dem = {}
    for y0 in range(h):
        for x0 in range(w):
            if m[y0, x0] and not nh[y0, x0]:
                k += 1; st = [(y0, x0)]; nh[y0, x0] = k; c = 0
                while st:
                    y, x = st.pop(); c += 1
                    for dy in (-1, 0, 1):
                        for dx in (-1, 0, 1):
                            Y, X = y + dy, x + dx
                            if 0 <= Y < h and 0 <= X < w and m[Y, X] and not nh[Y, X]:
                                nh[Y, X] = k; st.append((Y, X))
                dem[k] = c
    lon = max(dem.values())
    for i, c in dem.items():
        if c < 12 and c < lon * .05:
            a[nh == i] = 0
    return Image.fromarray(a)


def chau():
    mai, dao, tac, cuc = to("chau-nho-chup.png", 64)
    for t, f in (("tet-mai", mai), ("tet-dao", dao), ("tet-quat", tac), ("tet-cuc", cuc)):
        f.save(FEST / f"{t}.png")
    mai, dao, tac, cuc = to("chau-tet-chup.png", 128)
    mai.save(FEST / "tet-mai-to.png"); dao.save(FEST / "tet-dao-to.png"); mai.save(ROOT / "art/final/props/room2-cay-mai.png")


def chieu(w, h):
    """chiếu viền đỏ (LimeZu Japanese 5) kéo ra đúng khổ bằng cách lặp hoa văn, không phóng"""
    a = M.hinh("jp:5"); o = Image.new("RGBA", (w, h)); e = 4
    g = lambda v, n, m: v if v < e else m - (n - v) if v >= n - e else e + (v - e) % (m - 2 * e)
    for y in range(h):
        for x in range(w):
            o.putpixel((x, y), a.getpixel((g(x, w, a.width), g(y, h, a.height))))
    return o


def tham(w, h):
    """thảm đỏ viền vàng kéo dài: lấy tấm thảm chùi chân LimeZu, giữ mép, kéo phần giữa"""
    a = M.hinh("g:148,169,172,187"); o = Image.new("RGBA", (w, h)); g = lambda v, n, m: v if v < 6 else m - (n - v) if v >= n - 6 else 6
    for y in range(h):
        for x in range(w):
            o.putpixel((x, y), a.getpixel((g(x, w, a.width), g(y, h, a.height))))
    return o


def hanh_lang():
    """hành lang tầng 12 đêm Noel: 320 x 204, chân tường ở hàng 91. Cửa vẽ rời (cua.png, 8 khung mở dần, khung nào cũng 22 x 32)"""
    W, H, T0, WB = 320, 204, 45, 91
    im = Image.new("RGBA", (W, H), (31, 26, 36, 255)); px = im.load()
    t = M.WALLS.crop((8, 9 * 32, 24, 9 * 32 + 32)); T = t.load(); cao = WB - T0; seq = list(range(18)) + [17] * (cao - 32) + list(range(18, 32))
    for y, s in enumerate(seq):
        for x in range(W):
            px[x, T0 + y] = T[x % 16, s]
    c, h = 1, 14; F = M.FLOORS.crop((c * 64 + 16, h * 32, c * 64 + 32, h * 32 + 32)).load()       # hàng trên có bóng chân tường, hàng dưới là gạch trơn
    for y in range(WB, H):
        for x in range(W):
            px[x, y] = F[x % 16, y - WB if y - WB < 16 else 16 + (y - WB) % 16][:3] + (255,)

    def dat(k, cx, by, bong=True):
        f = M.hinh(k) if isinstance(k, str) else k; x0, y0 = int(round(cx - f.width / 2)), int(by - f.height)
        if bong and by > WB + 2:
            q = f.load()
            for y in range(max(0, f.height - 8), f.height):
                for x in range(f.width):
                    X, Y = x0 + x + 1, y0 + y + 2
                    if q[x, y][3] and 0 <= X < W and WB <= Y < H:
                        p = px[X, Y]; px[X, Y] = (int(p[0] * .84), int(p[1] * .82), int(p[2] * .86), 255)
        im.alpha_composite(f, (x0, y0))
    dat(tham(296, 30), 160, WB + 66, False)
    for x in (55, 160, 265):
        dat("g:148,169,172,187", x, WB + 15, False)
    dat("lr:17", 18, WB + 9); dat("lr:17", 302, WB + 9)
    dat("jp:111", 76, WB + 9); dat("jp:114", 181, WB + 9); dat("jp:113", 244, WB + 9)
    dat("xm:21", 92, WB + 16); dat("xm:22", 228, WB + 16); dat("xm:69", 286, WB + 8)
    dat("xm:65", 20, WB - 18, False); dat("xm:66", 301, WB - 18, False)
    im.save(LE / "hanh-lang.png")
    d = Image.open(M.AO / "animated_door_condominium.png").convert("RGBA"); fr = [d.crop((k * 48, 0, k * 48 + 48, 32)) for k in range(8)]; b = fr[0].getbbox()
    o = Image.new("RGBA", (8 * (b[2] - b[0]), b[3] - b[1]))
    for k, f in enumerate(fr):
        f = f.crop(b); s = Image.new("RGBA", f.size); q = s.load()
        for y in range(5, f.height - 1):                         # trong nhà sáng đèn: vách vàng, sàn gỗ
            for x in range(2, f.width - 2):
                q[x, y] = (246, 222, 160, 255) if y < 22 else (58, 58, 80, 255) if y == 22 else (206, 150, 98, 255)
        s.alpha_composite(f); o.alpha_composite(s, (k * f.width, 0))
    o.save(LE / "cua.png"); print("cửa", o.size, b)
    for k, n in enumerate((25, 26, 24)):                        # ba hộp quà cầm tay, theo thứ tự ba tấm ghi chú trong chuyện
        M.hinh(f"xm:{n}").save(LE / f"qua{k}.png")


def den_cay():
    """đèn cầy đỏ (LimeZu): 3 khung cháy, 1 khung tắt"""
    a = Image.open(M.AO / "animated_candle_red_left.png").convert("RGBA"); fr = [a.crop((k * 16, 0, k * 16 + 16, 32)) for k in range(3)]
    b = (min(f.getbbox()[0] for f in fr), min(f.getbbox()[1] for f in fr), max(f.getbbox()[2] for f in fr), max(f.getbbox()[3] for f in fr)); w, h = b[2] - b[0], b[3] - b[1]
    o = Image.new("RGBA", (w * 4, h)); [o.alpha_composite(f.crop(b), (k * w, 0)) for k, f in enumerate(fr)]
    f = fr[0].crop(b); q = f.load()                              # khung tắt: bỏ ngọn lửa với quầng sáng, còn thân đèn với cái tim
    for y in range(7, h):
        for x in range(w):
            if q[x, y][3] and q[x, y][1] > 150:                  # ánh lửa rọi trên thân đèn
                q[x, y] = (206, 92, 104, 255)
    for y in range(7):
        for x in range(w):
            q[x, y] = (0, 0, 0, 0) if y < 6 or x in (0, w - 1) else (70, 70, 94, 255) if x in (1, w - 2) else (224, 112, 112, 255)
    q[w // 2, 5] = (58, 58, 80, 255)
    o.alpha_composite(f, (3 * w, 0)); q = o.load()
    for x in range(4 * w):                                       # bóng đổ ở góc chân đèn: bỏ, vì ghim trên màn hình chớ không đặt dưới đất
        if x % w in (0, w - 1):
            q[x, h - 1] = (0, 0, 0, 0)
    o.save(LE / "den-cay.png"); print("đèn cầy", w, h)


def vien(f, chan=0):
    """viền chung 1 điểm ở chỗ hình bị hở viền (chừa mấy hàng chân)"""
    V = (*C("3a3a50"), 255); o = Image.new("RGBA", (f.width + 2, f.height + 2)); o.alpha_composite(f, (1, 1)); q = o.load(); them = []
    for y in range(o.height - chan):
        for x in range(o.width):
            if q[x, y][3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                X, Y = x + dx, y + dy
                if 0 <= X < o.width and 0 <= Y < o.height - chan and q[X, Y][3] and sum(q[X, Y][:3]) > 300:
                    them.append((x, y)); break
    for x, y in them:
        q[x, y] = V
    return o.crop(o.getbbox())


def coc():
    """cọc lồng đèn cắm trong công viên, cái đèn ông sao Bé Na cầm, chậu vạn thọ"""
    do, vang, sao, tho = to("coc-den-chup.png", 64)
    do.save(FEST / "lantern-coc-do.png"); vang.save(FEST / "lantern-coc-vang.png"); sao.save(FEST / "star-coc.png"); tho.save(FEST / "tet-van-tho.png")
    cam = sao.crop((0, 0, sao.width, 23)); cam.crop(cam.getbbox()).save(LE / "den-sao-cam.png")


def mam():
    qua, dua, banh, trong = to("mam-le-chup.png", 64)
    qua.save(FEST / "tet-mam.png"); dua.save(FEST / "tet-dua.png"); banh.save(FEST / "tet-banh.png"); trong.save(FEST / "trong-to.png"); return banh


def ga():
    """Đại Ca trùm khăn ren đi hù ma (bản lớn, bay trên mái), rồi tuột khăn đứng giữa sân (bản nhỏ, cỡ con gà trong game); đèn cá chép"""
    a = to("ga-ma-chup.png", 64)
    for k in range(2):
        a[k].save(LE / f"ga-ma{k}.png")
    b = to("ga-nho-chup.png", 64, tol=30)
    for k in range(2):
        f = b[k].copy(); q = f.load()
        for y in range(f.height):                               # mép còn ám nền: đỏ tím thì về màu viền
            for x in range(f.width):
                r, g, bl, m = q[x, y]
                if m and r > 110 and g < 60 and bl > 55:
                    q[x, y] = (*C("3a3a50"), 255)
        vien(f, 3).save(LE / f"ga-khan{k}.png")
    ca = b[2]; ca = sach(ca.crop((0, 9, ca.width, ca.height))).copy(); q = ca.load()        # bỏ cây que, chừa con cá
    for y in range(ca.height):
        for x in range(ca.width):
            r, g, bl, m = q[x, y]
            if m and bl > 60 and r > 100 and g < 90:
                q[x, y] = (150, 38, 56, 255)
    ca = vien(ca.crop(ca.getbbox())); ca.save(FEST / "carp.png"); ca.save(ROOT / "art/final/props/room2-den-ca-chep.png"); print("cá chép", ca.size, "mâm bánh", b[3].size)
    return ca, vien(b[3])


CHU = {"P": "xxx x.x xxx x.. x..", "H": "x.x x.x xxx x.x x.x", "U": "x.x x.x x.x x.x xxx", "C": "xxx x.. x.. x.. xxx", "L": "x.. x.. x.. x.. xxx", "O": "xxx x.x x.x x.x xxx",
       "/": "..x .x.", "^": ".x. x.x", ".": ".x."}


def cau_doi():
    """hai vế câu đối: PHÚC, LỘC viết dọc"""
    r = []
    for chu in ("PH/UC", "L^O.C"):
        o = Image.new("RGBA", (8, 34), (*C("3a3a50"), 255)); q = o.load(); ho = [CHU[c].split() for c in chu]; cao = sum(len(h) for h in ho) + sum(1 for c in chu if c not in "/^.") - 1
        for y in range(1, 33):
            for x in range(1, 7):
                q[x, y] = (*C("f6c94a" if y in (1, 32) else "d23a3a"), 255)
        y = 2 + (30 - cao) // 2
        for c, h in zip(chu, ho):
            for d in h:
                for x, v in enumerate(d):
                    if v == "x":
                        q[2 + x, y] = (*C("ffec9a"), 255)
                y += 1
            y += 0 if c in "/^" or (c == "O" and "." in chu) else 1
        r.append(o)
    r[0].save(FEST / "tet-doi-l.png"); r[1].save(FEST / "tet-doi-r.png")
    w = Image.new("RGBA", (62, 34)); w.alpha_composite(r[0], (0, 0)); w.alpha_composite(r[1], (54, 0)); w.save(ROOT / "art/final/props/room2-cau-doi.png")
    return r


def v13():
    """mượn hàm dựng sạp của make_v13_festival.py mà không chạy cả file đó"""
    ten = {"SING", "H", "K", "INK", "RED", "GOLD", "GRN", "WHT", "HEART", "GARD"}
    t = ast.parse((Path(__file__).parent / "make_v13_festival.py").read_text("utf-8")); giu = []
    for n in t.body:
        if isinstance(n, (ast.Import, ast.ImportFrom, ast.FunctionDef)):
            giu.append(n)
        elif isinstance(n, ast.Assign):
            d = n.targets[0]; d = d.elts[0] if isinstance(d, ast.Tuple) else d
            if isinstance(d, ast.Name) and d.id in ten:
                giu.append(n)
    g = {"__file__": str(Path(__file__).parent / "make_v13_festival.py")}; exec(compile(ast.Module(giu, []), "v13", "exec"), g); return g


def sap(banh, tra):
    """sạp Tết: hộp quà, mâm bánh tét, chậu tắc; sạp Trung Thu: mâm bánh với bình trà, lồng đèn"""
    g = v13(); st = g["stall"]; tac = Image.open(FEST / "tet-quat.png").convert("RGBA"); den = Image.open(FEST / "lantern-red.png").convert("RGBA"); sao = Image.open(FEST / "star-yellow.png").convert("RGBA")
    st(g["RED"], g["RED_D"], g["GOLD"], 46, None, [(tac, 37, 37), (banh, 16, 38)]).save(FEST / "stall-tet.png")
    st(g["RED"], g["RED_D"], g["GOLD_L"], 46, sao.crop((0, 0, 23, 22)), [(tra, 14, 38), (den.crop((0, 0, 11, 14)), 37, 35)]).save(FEST / "stall-tt.png")


def icon(d):
    """thay hình trong tờ icon 32 điểm, giữ nguyên chỗ"""
    P = ROOT / "art/final/icons/items-32.png"; j = json.loads(P.with_suffix(".json").read_text("utf-8"))["icons"]; s = Image.open(P).convert("RGBA")
    for k, im in d.items():
        x, y = j[k][:2]; im = im.crop(im.getbbox())
        if im.width > 32 or im.height > 32:
            x0 = max(0, (im.width - 32) // 2); im = im.crop((x0, 0, x0 + min(32, im.width), min(32, im.height)))
        s.paste((0, 0, 0, 0), (x, y, x + 32, y + 32)); s.alpha_composite(im, (x + (32 - im.width) // 2, y + (32 - im.height) // 2))
    s.save(P)


def mon():
    """mấy dĩa đồ ăn bà con đem qua đêm giao thừa (LimeZu)"""
    for k, n in (("ba_tu", 384), ("be_na", 387), ("lan_nguoi_yeu", 385), ("chu_nam_ga", 386), ("chi_mai_chung_cu", 389)):
        M.hinh(f"kt:{n}").save(LE / f"mon-{k}.png")


def ong_tam():
    """ông Tám ở chung cư: bác Sáu đổi áo xanh, tóc bạc trắng cho giống hình chân dung"""
    A = ROOT / "art/final/anim"
    for d in A.glob("ped-sau-*"):
        o = A / d.name.replace("ped-sau", "ped-ongtam"); o.mkdir(exist_ok=True)
        for p in d.glob("*.png"):
            a = np.asarray(Image.open(p).convert("RGBA")).astype(int).copy(); h = a.shape[0]; r, g, b, m = (a[..., i] for i in range(4)); y = np.arange(h)[:, None] * np.ones((1, a.shape[1]), int)
            xam = (m > 0) & (np.abs(r - g) < 22) & (np.abs(g - b) < 26) & (r > 110); ao = (m > 0) & (y > h * .64) & (y < h * .86) & (r > g) & (g > b) & (r - b > 24) & (r - b < 100) & (r > 120)
            a[xam, :3] = np.clip(a[xam, :3] * 1.18 + 14, 0, 255); L = a[ao, :3].mean(1); a[ao, 0], a[ao, 1], a[ao, 2] = L * .72, L * 1.0, np.clip(L * 1.2, 0, 255)
            Image.fromarray(a.astype(np.uint8)).save(o / p.name)


def san_dem():
    """sân thượng khu trọ ban đêm (st-xa + st-nen của LimeZu): tối đi, vài ô cửa sổ còn sáng, chỗ trời để trống cho pháo bông nổ phía sau mấy mái nhà"""
    xa = Image.open(ROOT / "art/final/props/st-xa.png").convert("RGBA"); nen = Image.open(ROOT / "art/final/props/st-nen.png").convert("RGBA")
    o = Image.new("RGBA", (320, 180)); o.alpha_composite(xa); a = np.asarray(o).astype(int); m = a[..., 3] > 0; r, g, b = a[..., 0], a[..., 1], a[..., 2]
    kinh = m & (b > 170) & (b - r > 18) & (g > 140) & (g > r)      # ô kính
    nh = np.zeros(m.shape, int); k = 0; o_kinh = []
    for y0, x0 in zip(*np.where(kinh)):
        if nh[y0, x0]:
            continue
        k += 1; st = [(y0, x0)]; nh[y0, x0] = k; c = []
        while st:
            y, x = st.pop(); c.append((y, x))
            for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0), (1, 1), (-1, -1), (1, -1), (-1, 1)):
                Y, X = y + dy, x + dx
                if 0 <= Y < 180 and 0 <= X < 320 and kinh[Y, X] and not nh[Y, X]:
                    nh[Y, X] = k; st.append((Y, X))
        w, h = max(p[1] for p in c) - min(p[1] for p in c) + 1, max(p[0] for p in c) - min(p[0] for p in c) + 1
        if 9 <= w <= 16 and 6 <= h <= 13 and len(c) >= w * h * .7:
            o_kinh.append(c)
    n = np.asarray(nen).astype(int); mn = n[..., 3] > 0; a[mn] = n[mn]
    T = np.array([[.34, .33, .46]]); D = np.array([[10, 10, 30]]); t = a[..., :3] * T + D
    san = mn.copy(); san[:62] = False; t[san] = (a[..., :3] * np.array([[.46, .40, .50]]) + np.array([[12, 9, 24]]))[san]
    for i, c in enumerate(o_kinh):
        if i % 3 == 1:
            continue
        ys = [p[0] for p in c]; y0 = min(ys); h = max(ys) - y0 + 1
        for y, x in c:
            if not mn[y, x]:
                t[y, x] = (252, 214, 128) if (y - y0) < h * .55 else (232, 172, 92)
    z = np.zeros((180, 320, 4), np.uint8); z[..., :3] = np.clip(t, 0, 255); z[..., 3] = np.where(m | mn, 255, 0); Image.fromarray(z).save(LE / "san-dem.png"); print("sân đêm: ô cửa", len(o_kinh))


if __name__ == "__main__":
    chau(); hanh_lang(); den_cay(); chieu(84, 36).save(LE / "chieu.png"); coc(); banh = mam(); ca, tra = ga(); doi = cau_doi(); sap(banh, tra); mon(); ong_tam(); san_dem()
    cd = Image.new("RGBA", (24, 32)); cd.alpha_composite(doi[0].crop((0, 1, 8, 33)), (2, 0)); cd.alpha_composite(doi[1].crop((0, 1, 8, 33)), (14, 0))
    icon({"d-banh-chung": banh, "cau-doi": cd, "den-ca-chep": ca, "cay-mai": Image.open(FEST / "tet-mai.png").convert("RGBA")})
