"""Bản 2.1.1: bên trong nhà hàng xóm (Nha.cs). Ghép toàn bộ từ LimeZu Modern Interiors / Exteriors (bắt buộc credit), không vẽ tay.
Mỗi nhà một phòng 1x, game phóng 2 lần. Ra: art/final/props/nha/<mã>.png (tường, sàn, thảm, đồ treo tường), do.png (đồ vật xếp chung một tờ), nha.json (đồ đứng ở đâu, chặn chỗ nào)
Toạ độ: px của phòng, gốc góc trên trái; đồ vật tính theo giữa đáy.
Chạy:  python -X utf8 art/src/make_nha_v22.py [mã nhà...]   rồi  python -X utf8 art/work/v21/sync.py"""
import json
import sys
from pathlib import Path

from PIL import Image

from meo_moi import khung as meo

ROOT = Path(__file__).resolve().parents[2]
MI = Path("F:/moderninteriors-win/1_Interiors/16x16")
RB, SI, AO = MI / "Room_Builder_subfiles", MI / "Theme_Sorter_Shadowless_Singles", Path("F:/moderninteriors-win/3_Animated_objects/16x16/spritesheets")
OUT = ROOT / "art/final/props/nha"
INK, TRANG = (58, 58, 80, 255), (248, 248, 248, 255)
VIEN, TREN, TUONG, DUOI = 8, 6, 34, 8                 # viền hai bên, viền trên, tường cao, viền dưới
WALLS = Image.open(RB / "Room_Builder_Walls_16x16.png").convert("RGBA")
FLOORS = Image.open(RB / "Room_Builder_Floors_16x16.png").convert("RGBA")
GEN = Image.open(MI / "Theme_Sorter/1_Generic_16x16.png").convert("RGBA")
BO = {"lr": "2_Living_Room_Singles_Shadowless", "bd": "4_Bedroom_Singles_Shadowless", "kt": "12_Kitchen_Singles_Shadowless", "lb": "5_Classroom_and_Library_Singles_Shadowless", "ar": "7_Art_Singles_Shadowless",
      "jp": "20_Japanese_Interiors_Singles_Shadowless", "bs": "14_Basement_Singles_Shadowless", "fi": "9_Fishing_Singles_Shadowless", "cd": "26_Condominium_Singles_Shadowless", "gr": "16_Grocery_Store_Singles_Shadowless",
      "mu": "22_Museum_Singles_Shadowless", "ms": "6_Music_and_Sport_Shadowless", "cl": "21_Clothing_Store_Singles_Shadowless", "bt": "3_Bathroom_Singles_Shadowless", "by": "10_Birthday_Party_Singles_Shadowless",
      "xm": "15_Christmas_Singles_Shadowless", "hw": "11_Halloween_Singles_Shadowless", "ic": "24_Ice_Cream_Shop_Singles_Shadowless", "gy": "8_Gym_Singles_Shadowless", "tv": "23_Television_and_Film_Studio_Singles_Shadowless"}
_f, _p = {}, {}


def hinh(k):
    """'lr:90' đồ rời LimeZu; 'g:x0,y0,x1,y1' cắt từ tờ Generic; 'f:đường dẫn' ảnh trong art/final; 'e:Tên' đồ ngoài trời (xem map21.pic)"""
    if k in _p:
        return _p[k]
    t, n = k.split(":", 1)
    if t == "g":
        im = GEN.crop(tuple(int(v) for v in n.split(",")))
    elif t == "f":
        im = Image.open(ROOT / "art/final" / (n + ".png")).convert("RGBA")
    elif t == "e":
        import map21
        im = map21.pic(n)
    else:
        if t not in _f:
            _f[t] = {p.stem.split("_")[-1]: p for p in (SI / BO[t]).glob("*.png")}
        im = Image.open(_f[t][n]).convert("RGBA")
    _p[k] = im.crop(im.getbbox())
    return _p[k]


def khung(ten, fw, i, sel=None):
    """một khung (hay nhiều khung) của tờ hoạt ảnh nội thất, cắt chung một khung bao"""
    im = Image.open(AO / (ten + ".png")).convert("RGBA"); fr = [im.crop((k * fw, 0, k * fw + fw, im.height)) for k in (sel or [i])]
    b = [f.getbbox() for f in fr]; b = (min(q[0] for q in b), min(q[1] for q in b), max(q[2] for q in b), max(q[3] for q in b)); return [f.crop(b) for f in fr]


def dat_len(duoi, *tren):
    """đặt đồ nhỏ lên mặt bàn, mặt tủ: (hình, lệch x so với giữa, đáy cách đỉnh hình dưới mấy điểm)"""
    top = max(0, max(h.height - y for h, x, y in tren)); im = Image.new("RGBA", (duoi.width, duoi.height + top)); im.alpha_composite(duoi, (0, top))
    for h, x, y in tren:
        im.alpha_composite(h, (duoi.width // 2 + x - h.width // 2, top + y - h.height))
    return im


def ke_bep(mat, truoc):
    """một khúc kệ bếp: mặt bàn trên, mặt trước dưới"""
    a, b = hinh(mat), hinh(truoc); im = Image.new("RGBA", (max(a.width, b.width), a.height + b.height - 1)); im.alpha_composite(a, (0, 0)); im.alpha_composite(b, (0, a.height - 1)); return im


def cua_so():
    """cửa sổ rèm trắng (Bedroom 425 + 426); kính tô màu đêm (15,20,55) để game đổi theo trời"""
    w = Image.new("RGBA", (48, 48)); w.alpha_composite(Image.open(SI / BO["bd"] / "Bedroom_Singles_Shadowless_425.png").convert("RGBA") if (SI / BO["bd"] / "Bedroom_Singles_Shadowless_425.png").exists() else _dai("bd", 425), (0, 0)); w.alpha_composite(_dai("bd", 426), (32, 0)); return to_kinh(w.crop(w.getbbox()))


def ngoai_cua(w, *do):
    """đặt cảnh ngoài trời LimeZu vô khung kính: (hình, x, y góc trên trái tính trong cửa sổ). Chỗ trống vẫn là trời để game đổi màu"""
    w = w.copy(); px = w.load()
    for im, x0, y0 in do:
        im = hinh(im) if isinstance(im, str) else im; q = im.load()
        for y in range(im.height):
            for x in range(im.width):
                X, Y = x0 + x, y0 + y
                if q[x, y][3] and 0 <= X < w.width and 0 <= Y < w.height and px[X, Y][:3] == (15, 20, 55):
                    px[X, Y] = q[x, y]
    return w


def _dai(t, n):
    """đồ rời, giữ nguyên khung gốc (để ghép nhiều khúc)"""
    hinh(f"{t}:{n}"); return Image.open(_f[t][str(n)]).convert("RGBA")


def to_kinh(w):
    px = w.load()
    for y in range(w.height):
        for x in range(w.width):
            r, g, b, a = px[x, y]
            if a and b > r + 25 and b > 150:
                px[x, y] = (15, 20, 55, 255)
    return w


def lat(k):
    """lật trái phải"""
    return (hinh(k) if isinstance(k, str) else k).transpose(Image.FLIP_LEFT_RIGHT)


def anh_cu(loai="ped-man"):
    """ảnh chân dung cũ: đầu với vai của một nhân vật LimeZu đổi sang trắng đen, lồng khung nhỏ"""
    ng = Image.open(ROOT / f"art/final/anim/{loai}-idle-down/f0.png").convert("RGBA"); ng = ng.crop(ng.getbbox()); trong = Image.new("RGBA", (16, 16), (196, 192, 186, 255)); trong.alpha_composite(ng.crop((0, 0, ng.width, 16)), ((16 - ng.width) // 2, 0)); px = trong.load()
    for y in range(trong.height):
        for x in range(trong.width):
            r, g, b, a = px[x, y]; v = min(240, int(max(0, r * .3 + g * .55 + b * .15 - 34) * 1.3 + 22)) if (r, g, b) != (196, 192, 186) else 150; px[x, y] = (min(255, v + 10), v, max(0, v - 14), 255)
    return khung_nho(trong)


MAU_BAC = {"o": "3a3a50", "W": "f6f4f0", "w": "d6d6e0", "v": "a9abc0", "S": "f7d3ae", "s": "e6b48a", "m": "c98d68", "g": "8f8b9a", "e": "4a3c4c", "l": "b8685a", "c": "f0b894", "K": "efe6cc", "k": "d3c6a2", "q": "a8987a", "y": "8a7a60"}
BAC = """....oooooooo....
..ooWWWWWWWWoo..
.oWWWWWWWWWWwwo.
.oWWSSSSSSSSwvo.
.oWSSSSSSSSSsvo.
.oWSggSSSSggsvo.
.owSSeSSSSeSsvo.
..osSSSssSSSmo..
..oscSSmmSScmo..
..osSWWWWWWsmo..
...osSWllWsmo...
...osSWWWWsmo...
....osWWWwmo....
.qkKkooWWookKkq.
qKKKKKkoWokKKKKq
qKKKKKKkokKKKKKq""".split()
SAO = "....#.... ....#.... ...###... ######### .#######. ..#####.. ..#####.. .###.###. .#.....#.".split()
hx = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def cham(rows, mau, im, x0=0, y0=0):
    """chấm tay: mỗi chữ là một điểm màu, dấu chấm là bỏ trống"""
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if c != ".":
                im.putpixel((x0 + x, y0 + y), hx(mau[c]))
    return im


def khung_nho(trong):
    """khung hình để bàn: viền lấy từng hàng của khung gỗ bảo tàng (Museum 91), mỏng 3 điểm"""
    a = hinh("mu:91"); w, h = trong.width + 6, trong.height + 6; o = Image.new("RGBA", (w, h))
    for i in range(3):
        o.paste(a.crop((10, i, 11, i + 1)).resize((w, 1)), (0, i)); o.paste(a.crop((10, a.height - 1 - i, 11, a.height - i)).resize((w, 1)), (0, h - 1 - i))
    for i in range(3):
        o.paste(a.crop((i, 10, i + 1, 11)).resize((1, h - 2)), (i, 1)); o.paste(a.crop((a.width - 1 - i, 10, a.width - i, 11)).resize((1, h - 2)), (w - 1 - i, 1))
    o.paste(trong, (3, 3)); return o


def anh_bac():
    """ảnh Bác Hồ, bằng cỡ hình ông Tư. Anh chủ game dặn vẽ (2026-12-29): LimeZu không có nên chân dung chấm tay từng điểm, khung là của LimeZu"""
    return khung_nho(cham(BAC, MAU_BAC, Image.new("RGBA", (16, 16), hx("a9c6cf"))))


def la_co(w=30, h=20):
    """lá cờ đỏ sao vàng treo riêng trên vách, cũng chấm tay"""
    o = Image.new("RGBA", (w, h), INK); [o.putpixel((x, y), hx("e8584a" if y == 1 else "bd2a29" if x % 9 > 6 else "d8342d")) for x in range(1, w - 1) for y in range(1, h - 1)]
    return cham(SAO, {"#": "ffdd44"}, o, (w - 9) // 2, (h - 9) // 2)


def bep_noi():
    """bếp gas với nồi nước dùng đang sôi: bếp Kitchen 148, thân nồi là Bucket 1 với mặt nước dùng của Hanging Cooking Pot 3 (Camping), hơi nóng cắt từ chảo trứng động. Mỗi khung hơi để hai nhịp cho nó bay chậm"""
    noi = hinh("e:tr:Bucket_1").copy(); noi.alpha_composite(hinh("e:tr:Hanging_Cooking_Pot_3").crop((11, 9, 23, 15)), (2, 3)); nen = dat_len(hinh("kt:148"), (noi, 0, 12)); ra = []
    for f in khung("animated_kitchen_pan_with_omelette", 32, 0, range(8)):
        hoi = f.crop((0, 0, 12, 18)); im = Image.new("RGBA", (nen.width, nen.height + 13)); im.alpha_composite(nen, (0, 13)); q = hoi.load()
        for y in range(hoi.height):
            for x in range(hoi.width):
                if q[x, y][3] and min(q[x, y][:3]) > 200 and 0 <= y < 18:
                    X, Y = x + 2, y; r, g, b, a = im.getpixel((X, Y)); k = .62; im.putpixel((X, Y), (236, 236, 242, 150) if not a else tuple(int(v * (1 - k) + 240 * k) for v in (r, g, b)) + (255,))
        ra += [im, im]
    return ra


ROM = {0: (232, 200, 120), 1: (206, 164, 88), 2: (170, 126, 64)}


def chuong_ga():
    """chuồng gà: cái cũi gỗ LimeZu, nệm trắng với gối đổi màu thành rơm. Trả về (lưng chuồng, mặt trước) để gà đứng lọt ở giữa"""
    c = hinh("bd:497").copy(); px = c.load()
    for y in range(c.height):
        for x in range(c.width):
            r, g, b, a = px[x, y]
            if a and b > 150 and b >= r - 25:                       # trắng, tím nhạt, xanh nhạt: nệm, gối, khe nan
                px[x, y] = ROM[0 if r > 225 else 1 if r > 170 else 2] + (255,)
    truoc = c.copy(); q = truoc.load(); cat = 13
    for y in range(cat):
        for x in range(c.width):
            q[x, y] = (0, 0, 0, 0)
    return c, truoc


def khung_anh(k, im, x, y, nen):
    """hình treo tường: khung bảo tàng, trong là nhân vật hay con vật có sẵn"""
    f = hinh(k).copy(); w, h = f.size; t = Image.new("RGBA", (w - x * 2, h - y * 2), nen); b = im.crop(im.getbbox()); t.alpha_composite(b, ((t.width - b.width) // 2, max(0, t.height - b.height))) if b.height <= t.height and b.width <= t.width else t.alpha_composite(b.crop((b.width - t.width if b.width > t.width else 0, 0, b.width, t.height)), (max(0, (t.width - b.width) // 2), max(0, 1)))
    f.paste(t, (x, y)); return f


def keo(k, w):
    """kéo dài bàn, kệ: giữ hai đầu, lặp khúc giữa"""
    im = hinh(k) if isinstance(k, str) else k; a = im.width // 2 - 3; o = Image.new("RGBA", (w, im.height)); o.paste(im.crop((0, 0, a, im.height)), (0, 0)); b = im.width - a - 6; x = a
    while x < w - b:
        o.paste(im.crop((a, 0, a + min(6, w - b - x), im.height)), (x, 0)); x += 6
    o.paste(im.crop((im.width - b, 0, im.width, im.height)), (w - b, 0)); return o


def kinh_lon(w, h, chia):
    """vách kính sát trần (Basement 233, 238): khung lấy từng cột từng hàng của món gốc, kính tô màu đêm để game vẽ phố vô. chia: chỗ đặt nẹp giữa"""
    a, d = hinh("bs:233"), hinh("bs:238"); o = Image.new("RGBA", (w, h), (15, 20, 55, 255)); hang = lambda y: a.crop((8, y, 9, y + 1)).resize((w, 1))
    for y in range(4):
        o.paste(hang(y), (0, y))
    for i, y in enumerate(range(a.height - 3, a.height)):
        o.paste(hang(y), (0, h - 3 + i))
    cot = lambda im, x, X: o.paste(im.crop((x, 10, x + 1, 11)).resize((1, h - 7)), (X, 4))
    cot(a, 0, 0); cot(a, 1, 1); cot(a, 0, w - 1); cot(a, 1, w - 2)
    for c in chia:
        for i in range(4):
            cot(d, 14 + i, c - 2 + i)
    return o


class Nha:
    X0, TOP, WB = 10, 5, 42                              # sàn bắt đầu từ cột 10, tường từ hàng 5 tới hàng 42

    def __init__(self, ma, W, H, tuong, san, cua=None, cao=0):
        self.WB = Nha.WB + cao                           # cao: vách cao thêm mấy điểm
        self.ma, self.W, self.H, self.X1, self.FB = ma, W, H, W - 11, H - 9
        self.cua = cua or (W // 2 - 16, W // 2 + 16); self.do, self.treo, self.cho = [], [], {}
        im = self.im = Image.new("RGBA", (W, H), (31, 26, 36, 255)); px = im.load()
        cot, hang = tuong; t = WALLS.crop((cot * 176 + 8, hang * 32, cot * 176 + 24, hang * 32 + 32)); cao = self.WB - self.TOP      # 16x32: nét, mép trắng, thân tường, chân tường
        giua = 17 if len({t.getpixel((x, 17)) for x in range(16)}) == 1 or True else 17
        seq = list(range(0, 18)) + [giua] * (cao - 32) + list(range(18, 32)); T = t.load()
        for y, s in enumerate(seq):
            for x in range(self.X0 - 6, self.X1 + 6):
                px[x, self.TOP + y] = T[(x - self.X0) % 16, s]
        c, h = san; f = FLOORS.crop((c * 64, h * 32, c * 64 + 48, h * 32 + 32)); F = f.load()
        for y in range(self.WB, self.FB):
            k = (.72, .82, .9)[y - self.WB] if y < self.WB + 3 else 1
            for x in range(self.X0, self.X1):
                p = F[(x - self.X0) % 48, (y - self.WB) % 32]; px[x, y] = tuple(int(v * k) for v in p[:3]) + (255,)
        from PIL import ImageDraw
        d = ImageDraw.Draw(im); a, b = self.cua
        d.rectangle((self.X0 - 6, self.TOP, self.X0 - 1, self.FB + 6), fill=TRANG, outline=INK); d.rectangle((self.X1, self.TOP, self.X1 + 5, self.FB + 6), fill=TRANG, outline=INK)
        d.rectangle((self.X0 - 6, self.FB, a - 1, self.FB + 6), fill=TRANG, outline=INK); d.rectangle((b, self.FB, self.X1 + 5, self.FB + 6), fill=TRANG, outline=INK); d.line((self.X0 - 6, self.TOP, self.X1 + 5, self.TOP), fill=INK)
        self.tham(hinh("g:148,169,172,187"), (a + b) / 2, self.FB + 4)

    def tham(self, im, cx, by):
        im = hinh(im) if isinstance(im, str) else im; self.im.alpha_composite(im, (int(round(cx - im.width / 2)), int(by - im.height)))

    def tuong(self, id, im, cx, by, dieu_kien=None):
        """đồ treo trên tường. dieu_kien: tên cờ để game quyết có hiện hay không (vẽ rời), không có thì nướng vào nền"""
        im = hinh(im) if isinstance(im, str) else im; x, y = int(round(cx - im.width / 2)), int(by - im.height)
        if dieu_kien:
            self.do.append([id, im, cx, by, 0, 0, -999, dieu_kien]); return
        self.im.alpha_composite(im, (x, y)); self.treo.append([id, x, y, im.width, im.height])

    def vat(self, id, im, cx, by, sau=8, so=0, khi=None, rong=None):
        """đồ đứng dưới sàn. sau: bề dày chân chặn lối đi (0: đi xuyên), so: xếp lớp cộng thêm, khi: cờ hiện/ẩn"""
        fr = im if isinstance(im, list) else [hinh(im) if isinstance(im, str) else im]; self.do.append([id, fr if len(fr) > 1 else fr[0], cx, by, sau, rong, so, khi])
        if so > -900 and sau and not khi:                # bóng dưới chân đồ
            m = fr[0]; px, ap = self.im.load(), m.load(); x0, y0 = int(round(cx - m.width / 2)) + 1, int(by - m.height) + 2
            for y in range(max(0, m.height - 9), m.height):
                for x in range(m.width):
                    X, Y = x0 + x, y0 + y
                    if ap[x, y][3] and self.X0 <= X < self.X1 and self.WB <= Y < self.FB:
                        p = px[X, Y]; px[X, Y] = (int(p[0] * .84), int(p[1] * .82), int(p[2] * .86), 255)

    def nguoi(self, cho, x, y, huong, ngoi=False):
        """chỗ chủ nhà đứng, ngồi theo giờ"""
        self.cho[cho] = [x, y, huong, int(ngoi)]


NHA = {}


def nha(f):
    NHA[f.__name__] = f; return f


@nha
def ba_tu():
    n = Nha("ba_tu", 272, 160, (2, 12), (0, 13), cao=8)
    n.tuong("cua-so", cua_so(), 62, 45)
    n.vat("tivi", dat_len(hinh("lr:69"), (khung("animated_old_tv", 32, 0)[0], 0, 6)), 28, 63, 8)
    # gian giữa: ảnh Bác treo trên cao, ngay dưới là hình ông Tư để trên bàn thờ, cờ treo riêng một bên, tranh mình tặng bên kia
    n.tuong("la-co", la_co(), 105, 35); n.tuong("anh-bac", anh_bac(), 147, 30); n.treo.append(["hinh-ong", 136, 31, 22, 22])
    n.vat("tu-tho", dat_len(keo("lr:57", 48), (anh_cu(), 0, 3), (hinh("f:props/room2-binh-bong"), -17, 9), (hinh("lr:49"), 17, 9)), 147, 71, 20); n.vat("lu-huong", khung("animated_incense_burner_4_10_loop", 16, 0, range(13)), 147, 60, 0, 12)
    n.cho["tranh"] = [187, 41]; n.vat("dong-ho", "lr:90", 209, 60, 6, khi="dong-ho")
    # góc bếp
    n.vat("tu-bep", ke_bep("kt:80", "kt:94"), 233, 65, 9); n.vat("bep", bep_noi(), 250, 65, 9)
    n.vat("lu-nuoc", "ar:9", 245, 142, 8)
    # giường
    n.vat("giuong", "bd:97", 31, 106, 14); n.vat("quat", "f:props/room2-quat", 75, 83, 5)
    # bàn ăn
    chen = hinh("kt:379"); n.vat("ghe-trai", "kt:282", 78, 115, 5); n.vat("ghe-phai", lat("kt:282"), 130, 115, 5)
    n.vat("ban-an", "kt:309", 104, 118, 16); n.vat("chen-1", chen, 96, 105, 0, 20); n.vat("chen-2", chen, 112, 105, 0, 20); n.vat("chen-3", chen, 104, 110, 0, 20, "hieu")
    # chỗ ngồi may, ghế cho khách
    n.vat("ghe-may", "f:props/ghe-dau", 196, 108, 5); n.vat("ro-khau", "cl:198", 214, 109, 5); n.vat("ghe-khach", "f:props/ghe-dau", 174, 109, 5)
    n.vat("trai-cay", dat_len(hinh("lr:65"), (hinh("lr:48"), 0, 7)), 250, 106, 8); n.vat("cay", "lr:16", 22, 142, 6)
    n.nguoi("bep", 238, 78, "len"); n.nguoi("an", 129, 113, "trai", True); n.nguoi("may", 196, 105, "xuong", True)
    n.cho["ngoi"] = [79, 113, "phai", 1]; n.cho["ngoi2"] = [174, 106, "xuong", 1]                       # ngồi ghế đẩu thì nhấc lên cho thấy mặt ghế: nhìn thẳng 3 điểm, nhìn ngang 5 điểm
    return n


@nha
def be_na():
    n = Nha("be_na", 272, 152, (2, 15), (0, 12))
    n.tuong("cua-so", cua_so(), 78, 37)
    n.vat("giuong", "bd:134", 23.5, 80, 12); n.tuong("poster", "bd:478", 33, 31)
    # góc học
    n.tuong("tranh-na", "lb:33", 121, 26); n.vat("ghe-na", "lb:1", 121, 61, 5, -4); n.vat("ban-hoc", "lb:8", 121, 73, 8); n.vat("ghe-hoc", "f:props/ghe-dau", 145, 68, 5)
    n.vat("tu-ao", "bd:539", 162, 53, 8); n.cho["tranh"] = [196, 33]
    # bếp nhỏ
    giay = hinh("lr:28"); tl = hinh("kt:158").copy(); tl.alpha_composite(giay, (4, 1)); tl.alpha_composite(hinh("bd:451").crop((6, 0, 16, 10)), (5, 13))
    n.vat("noi-com", dat_len(ke_bep("kt:80", "kt:94"), (hinh("kt:195"), 0, 9)), 232, 57, 9); n.vat("tu-lanh", tl, 250, 57, 9)
    n.tham("bd:383", 186, 104)
    # góc chơi: thảm phố, nhà đồ chơi, tàu
    n.tham("f:props/room2-choi-tham", 62, 134); n.vat("nha-do-choi", "bd:505", 34, 112, 10); n.vat("tau", "bd:460", 66, 126, 0)
    n.vat("gau", "f:props/room2-gau-bong", 242, 132, 9); n.vat("thung", "f:props/thung-do", 204, 134, 9); n.vat("ghe-choi", "f:props/ghe-dau", 112, 122, 5)
    n.nguoi("ban", 121, 60, "xuong", True); n.nguoi("choi", 78, 112, "xuong", True); n.nguoi("me", 232, 70, "len")
    n.cho["ngoi"] = [145, 65, "xuong", 1]; n.cho["ngoi2"] = [112, 117, "trai", 1]
    return n


@nha
def lan_nguoi_yeu():
    n = Nha("lan_nguoi_yeu", 272, 152, (0, 6), (1, 6))
    n.tuong("cua-so", cua_so(), 40, 37); n.vat("cay", "lr:17", 72, 56, 6)
    n.vat("ke-sach", "lb:58", 102, 55, 8); n.vat("ke-sach-2", "lb:57", 128, 55, 8); n.vat("ke-nho", "lb:59", 148, 55, 8, khi="ke-nho")
    n.tuong("den-day", "lr:12", 230, 20); n.cho["tranh"] = [180, 35]
    # bàn viết: ngồi quay mặt ra
    n.vat("ghe-viet", "jp:125", 212, 65, 5, -4); n.vat("ban-viet", "lb:25", 212, 77, 9)
    for x, y in ((186, 74), (242, 82), (194, 98), (232, 106)):
        n.tham("lr:28", x, y)
    # hai ghế bành, bàn trà
    n.tham("g:131,211,172,239", 122, 124); n.vat("ghe-khach", "bs:205", 90, 108, 8, -4); n.vat("ghe-banh", "bs:202", 154, 108, 8, -4); n.vat("tra", "jp:39", 122, 114, 10); n.vat("den-cay", "lr:87", 176, 106, 4)
    giuong = hinh("bd:86").copy(); giuong.alpha_composite(hinh("lr:28"), (4, 7)); n.vat("giuong", giuong, 32, 126, 13)
    n.vat("thung-sach", "f:props/kien21", 246, 130, 8)
    n.nguoi("viet", 212, 63, "xuong", True); n.nguoi("doc", 154, 107, "xuong", True); n.nguoi("cua-so", 40, 53, "len")
    n.cho["ngoi"] = [90, 107, "xuong", 1]
    return n


@nha
def chu_nam_ga():
    n = Nha("chu_nam_ga", 272, 152, (2, 6), (1, 13))
    ga = Image.open(ROOT / "art/final/anim/ga-nho/f5.png").convert("RGBA")
    n.tuong("cua-so", ngoai_cua(cua_so(), ("e:tr:Tree_13", 4, 9)), 40, 37)
    # chuồng gà sát tường, tranh mình tặng treo ngay trên
    lung, truoc = chuong_ga(); n.cho["tranh"] = [96, 33]; n.vat("chuong", lung, 96, 66, 22, -10); n.vat("chuong-truoc", truoc, 96, 66, 0, 1); n.vat("quat", "f:props/room2-quat", 120, 64, 4); n.vat("mang-nuoc", "kt:379", 78, 67, 0)
    n.tuong("hinh-ga", khung_anh("mu:91", ga, 4, 4, (150, 196, 214, 255)), 130, 31)
    n.vat("tu-chen", "lr:38", 164, 55, 8)
    # trước khi mở quán: tủ với mấy cái cúp. Mở quán rồi: bảng thực đơn, quầy, thêm bàn cho khách
    cup = hinh("f:props/room2-cup-dai-ca"); n.vat("cup", dat_len(hinh("lr:57"), (cup, -8, 7), (cup, 7, 7)), 200, 54, 8, khi="nha"); n.tuong("bang", "lb:36", 200, 33, "quan")
    n.vat("tu-bep", ke_bep("kt:80", "kt:92"), 232, 57, 9); n.vat("bep", bep_noi(), 250, 57, 9)
    ghe = hinh("kt:280"); dep = hinh("jp:111"); dep = dep.crop((0, 0, dep.width // 2, dep.height))
    n.vat("ghe-trai", ghe, 32, 118, 5); n.vat("ghe-phai", lat(ghe), 86, 118, 5); n.vat("ban-an", "kt:310", 59, 121, 16); n.vat("tra", "jp:41", 59, 108, 0, 20); n.vat("dep", dep, 72, 124, 0, 3)
    n.vat("ghe-k1", ghe, 128, 106, 5, khi="quan"); n.vat("ghe-k2", lat(ghe), 182, 106, 5, khi="quan"); n.vat("ban-khach", "kt:310", 155, 109, 16, khi="quan"); n.vat("dia-1", "kt:387", 147, 96, 0, 20, "quan"); n.vat("dia-2", "kt:389", 164, 97, 0, 20, "quan")
    q = Image.new("RGBA", (48, ke_bep("kt:80", "kt:92").height)); [q.alpha_composite(ke_bep("kt:80", k), (i * 16, 0)) for i, k in enumerate(("kt:92", "kt:98", "kt:92"))]
    so_ = hinh("lb:25").crop((2, 1, 20, 12)); n.vat("quay", dat_len(q, (so_, -10, 13)), 232, 116, 9, khi="quan"); n.vat("bao-thoc", dat_len(hinh("gr:431"), (hinh("gr:429"), 0, 14)), 28, 82, 8)
    n.nguoi("chuong", 72, 80, "phai"); n.nguoi("ban", 86, 117, "trai", True); n.nguoi("quay", 230, 97, "xuong"); n.nguoi("co-nam", 236, 70, "len"); n.nguoi("khach", 128, 105, "phai", True); n.nguoi("khach2", 182, 105, "trai", True)
    n.cho["ngoi"] = [32, 117, "phai", 1]; n.cho["ga-ngu"] = [96, 59, "phai", 0]; n.cho["ga-quay"] = [246, 102, "trai", 0]; n.cho["ga-san"] = [96, 78, "phai", 0]; n.cho["ga-cua"] = [108, 136, "phai", 0]; n.cho["ga-xuong"] = [246, 126, "trai", 0]
    return n


@nha
def chi_mai_chung_cu():
    n = Nha("chi_mai_chung_cu", 272, 152, (0, 3), (1, 6))
    n.tuong("cua-so", kinh_lon(118, 37, (39, 78)), 119, 42)
    may = [dat_len(keo("ar:26", 50), (m, -12, 14), (m2, 12, 14)) for m, m2 in zip(khung("animated_control_room_facebook_scrolling", 16, 0, range(0, 12, 2)), khung("animated_control_room_facebook_scrolling", 16, 0, [(i + 5) % 12 for i in range(0, 12, 2)]))]
    n.vat("may", may, 216, 62, 12); n.vat("ghe-may", "bs:207", 216, 80, 0, 6)
    n.cho["tranh"] = [198, 32]; n.tuong("ap-phich", "cl:281", 251, 33)
    n.vat("tu-lanh", "kt:158", 20, 56, 9); q = ke_bep("kt:3", "kt:104"); b = Image.new("RGBA", (30, q.height)); b.alpha_composite(q.crop((0, 0, 14, q.height)), (0, 0)); b.alpha_composite(q.crop((0, 0, 16, q.height)), (14, 0))
    n.vat("ca-phe", dat_len(b, (hinh("kt:185"), -6, 11), (hinh("kt:397"), 8, 14)), 45, 56, 9)
    n.tham(_ghep("bd:378", "bd:379", "bd:380"), 52, 138); men = hinh("bd:60").crop((0, 0, 23, 13)); vien = Image.new("RGBA", (15, 13)); vien.paste(men.crop((0, 0, 8, 13)), (0, 0)); vien.paste(men.crop((16, 0, 23, 13)), (8, 0))
    n.vat("sofa", dat_len(_ghep("bs:4", "bs:5", "bs:6"), (hinh("bs:24"), -14, 18), (vien, 15, 21)), 52, 110, 12); n.vat("ban-tra", dat_len(hinh("lr:33"), (hinh("kt:394"), -7, 9), (hinh("lr:28"), 7, 11)), 52, 134, 9); n.vat("ghe-khach", "bs:212", 88, 122, 8)
    n.vat("ke", "lb:63", 246, 106, 9); n.vat("giuong", "bd:15", 232, 136, 14); n.vat("cay", "f:props/room2-cay-sanh", 184, 62, 5, khi="sanh"); n.vat("cay-nhua", "lr:14", 184, 62, 5, khi="nhua"); n.vat("giay", "cl:151", 111, 139, 0)
    n.nguoi("may", 216, 78, "len", True); n.nguoi("sofa", 66, 110, "xuong", True); n.nguoi("bac-sau", 38, 110, "xuong", True); n.nguoi("cua-so", 119, 52, "len"); n.cho["ngoi"] = [88, 122, "trai", 1]
    return n


def cua_go(w, h, chia):
    """cửa sổ gỗ mở toang: khung lấy từng hàng từng cột của khung gỗ bảo tàng (Museum 91), ở giữa để trống cho game vẽ sông vô"""
    a = hinh("mu:91"); o = Image.new("RGBA", (w, h), (15, 20, 55, 255)); D = 4
    for i in range(D):
        o.paste(a.crop((10, i, 11, i + 1)).resize((w, 1)), (0, i)); o.paste(a.crop((10, a.height - D + i, 11, a.height - D + i + 1)).resize((w, 1)), (0, h - D + i))
    for i in range(D):
        o.paste(a.crop((i, 10, i + 1, 11)).resize((1, h - 2)), (i, 1)); o.paste(a.crop((a.width - D + i, 10, a.width - D + i + 1, 11)).resize((1, h - 2)), (w - D + i, 1))
    for x, y in ((0, 0), (w - D, 0), (0, h - D), (w - D, h - D)):
        sx, sy = (0 if x == 0 else a.width - D), (0 if y == 0 else a.height - D); o.paste(a.crop((sx, sy, sx + D, sy + D)), (x, y))
    for c in chia:
        o.paste(a.crop((0, 10, 1, 11)).resize((1, h - 2 * D + 2)), (c - 2, D - 1)); o.paste(a.crop((1, 10, 3, 11)).resize((2, h - 2 * D + 2)), (c - 1, D - 1)); o.paste(a.crop((0, 10, 1, 11)).resize((1, h - 2 * D + 2)), (c + 1, D - 1))
    return o


def nho(im, k):
    """thu nhỏ một hình LimeZu làm cảnh ở xa: gộp điểm rồi kéo về đúng bảng màu của chính nó"""
    im = hinh(im) if isinstance(im, str) else im; w, h = max(1, round(im.width * k)), max(1, round(im.height * k)); s = im.convert("RGBa").resize((w, h), Image.BOX).convert("RGBA"); mau = list({p[:3] for p in im.getdata() if p[3] == 255}); px = s.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]; px[x, y] = min(mau, key=lambda m: (m[0] - r) ** 2 + (m[1] - g) ** 2 + (m[2] - b) ** 2) + (255,) if a > 120 else (0, 0, 0, 0)
    return s


def song_ngoai(w, h):
    """cảnh sông ngó từ cửa sổ nhà chú Tư: bờ bên kia thu nhỏ từ cây LimeZu, nước với cầu ván là hình LimeZu, bụi lau là hình của bãi sông. Chỗ trống là trời.
    Ảnh ra có ba phần chồng dọc: cảnh trọn (w x h), riêng mặt nước (w x h, để game cho nước trôi), chiếc xuồng nhỏ (hàng cuối)"""
    o = Image.new("RGBA", (w, h), (0, 0, 0, 0)); nuoc = hinh("e:tr:Pier_5").getpixel((8, 38)); sang = (94, 196, 206, 255); hz = 11
    o.paste(nuoc, (0, hz, w, h)); co = hinh("e:tr:Pier_Bridge_1"); xanh = max(((c, p) for c, p in co.getcolors(9999) if p[3] and p[1] > p[0] + 30 and p[1] > p[2] + 20), key=lambda q: q[0])[1]
    o.paste(xanh, (0, hz - 1, w, hz)); r = __import__("random").Random(5); x = -3
    while x < w:
        c = nho(f"e:tr:Tree_{r.choice((13, 25, 37, 49, 73, 121))}", r.uniform(.14, .22)); o.alpha_composite(c, (max(0, x), max(0, hz - c.height)), (max(0, -x), max(0, c.height - hz))) if x + c.width <= w else None; x += c.width - r.randint(0, 2)
    toi = tuple(int(v * .8) for v in nuoc[:3]) + (255,)
    for i in range(0, w):                                # bóng bờ bên kia in xuống nước
        if o.getpixel((i, hz - 3))[3]:
            o.putpixel((i, hz), toi)
            if i % 3:
                o.putpixel((i, hz + 1), toi)
    for y in range(hz + 2, h - 1, 2):                    # vệt sáng trên mặt nước, càng gần càng dài
        for _ in range(3):
            x0, d = r.randint(0, w - 1), 2 + (y - hz) // 3; [o.putpixel((q % w, y), sang) for q in range(x0, x0 + d)]
    mat = o.crop((0, hz, w, h))
    coc = hinh("e:tr:Pier_Pole_1").crop((5, 0, 12, 14)); van = hinh("e:tr:Pier_12").crop((0, 0, 32, 5)); y0 = h - 9
    for x in range(w - 26, w, 32):                       # cầu ván
        o.alpha_composite(van, (x, y0)) if x + 32 <= w else o.alpha_composite(van.crop((0, 0, w - x, 5)), (x, y0))
    ria = hinh("e:tr:Pier_16").crop((0, 5, 32, 9)); o.alpha_composite(ria.crop((0, 0, 26, 4)), (w - 26, y0 + 5)); o.alpha_composite(coc, (w - 28, y0 - 5)); o.alpha_composite(coc, (w - 11, y0 - 5))
    lau = hinh("f:props/song21/lau-nho"); o.alpha_composite(lau.crop((0, 0, lau.width, h - 4)), (1, 4)); g = hinh("f:props/song21/ghe-di"); xuong = nho(g.crop((0, 0, 54, 25)), .24); [xuong.putpixel((i, j), (0, 0, 0, 0)) for j in range(xuong.height) for i in range(xuong.width) if xuong.getpixel((i, j))[2] > xuong.getpixel((i, j))[0]]
    ra = Image.new("RGBA", (w, h * 2 + 8), (0, 0, 0, 0)); ra.paste(o, (0, 0)); ra.paste(mat, (0, h + hz)); ra.paste(xuong, (0, h * 2)); print("cảnh sông", (w, h), "xuồng", xuong.size); return ra


def gach(w, h):
    """miếng nền gạch tàu lót dưới bếp: cắt từ sàn gạch đỏ LimeZu (Floors cột 2 hàng 7), viền nét của bộ"""
    o = Image.new("RGBA", (w, h), INK); o.paste(FLOORS.crop((128, 7 * 32, 128 + w - 2, 7 * 32 + h - 2)), (1, 1)); return o


def chong_tre():
    """chõng: cái bàn mây xếp LimeZu (Camping Table 6) kéo dài, thêm gối ôm; mặt mây coi như chiếu"""
    c = keo("e:tr:Table_6", 46); px = c.load()
    for y in range(c.height):                            # bóng đổ nướng sẵn dưới gầm: bỏ
        for x in range(c.width):
            if 0 < px[x, y][3] < 255:
                px[x, y] = (0, 0, 0, 0)
    g = hinh("bd:86").crop((4, 2, 13, 17)); return dat_len(c.crop(c.getbbox()), (g, -17, 14))


def luoi_san(lo):
    """tấm lưới trải dưới sàn: mắt lưới là lưới bóng chuyền LimeZu (Beach Volley Net) xoay chéo 45 độ rồi lặp lại, viền bằng màu cuộn dây thừng. lo: cỡ lỗ rách chưa vá (0: lành)"""
    import math
    o_ = hinh("e:bi:Beach_Volley_Net_Middle_Modular"); W, H = 62, 27; im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); day = [(192, 120, 72, 255), (136, 82, 60, 255)]
    trong = lambda x, y: ((x - 31) / (29.5 + 1.6 * math.sin(y * .5))) ** 4 + ((y - 13) / (11.6 + 1.3 * math.sin(x * .31 + 1))) ** 4 < 1
    rach = lambda x, y: lo > 0 and ((x - 38) / (lo * 1.5 + math.sin(y * 1.7))) ** 2 + ((y - 13) / (lo + .8 * math.sin(x * 1.3))) ** 2 < 1
    for y in range(H):
        for x in range(W):
            if not trong(x, y):
                continue
            if not all(trong(x + a, y + b) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                im.putpixel((x, y), day[(x + y) // 2 % 2]); continue
            if rach(x, y):
                continue
            if (x + y) % 6 == 0 or (x - y) % 6 == 0:     # sợi ngang của lưới gốc nằm ở hàng 6, sợi dọc ở cột 6
                im.putpixel((x, y), o_.getpixel((6 if (x + y) % 6 == 0 else 4, 6 if (x - y) % 6 == 0 else 7) if (x + y) % 6 == 0 else (4, 6)))
    phao = hinh("fi:12").crop((11, 25, 15, 29))          # phao gắn dọc mép lưới
    for x, y in ((6, 3), (18, 0), (31, 0), (45, 0), (55, 4)):
        im.alpha_composite(phao, (x, y))
    return im


def bo_co(k):
    """bỏ mấy cọng cỏ dính dưới chân đồ ngoài trời"""
    im = hinh(k).copy(); px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a and g > r + 12:
                px[x, y] = (0, 0, 0, 0) if y > im.height - 4 or x > im.width - 3 or x < 1 else (107, 80, 82, 255)
    return im.crop(im.getbbox())


@nha
def tu_rau():
    n = Nha("tu_rau", 272, 152, (1, 9), (0, 16))
    n.tuong("cua-so", cua_go(66, 32, (33,)), 108, 40); song_ngoai(58, 24).save(OUT / "song.png", optimize=True)
    # góc trái: ba cây cần câu dựng sát vách, xô cá
    can = Image.new("RGBA", (40, 34)); [can.alpha_composite(hinh(f"fi:{k}"), (x, y)) for k, x, y in ((12, 0, 1), (13, 11, 0), (14, 22, 2))]; [can.putpixel((x, y), (235, 228, 242, 255)) for x, y in ((14, 15), (15, 15), (14, 16), (15, 16), (15, 14))]; n.vat("can-cau", can, 32, 57, 4)   # cây giữa quấn băng keo trắng
    n.tuong("ca-go", "fi:55", 60, 26); n.cho["tranh"] = [162, 33]
    n.vat("tu", "lr:51", 194, 57, 8); [n.im.putpixel((194, y), INK) for y in range(9, 15)]; n.tuong("den-bao", "e:tr:Lantern_3", 194, 30, "ngay"); den = Image.open("F:/modernexteriors-win/Modern_Exteriors_16x16/Animated_16x16/Animated_sheets_16x16/Camping_Lantern_4.png").convert("RGBA")
    n.tuong("den-bao", hinh("e:tr:Lantern_4"), 194, 30, "toi")
    # bếp than, củi, lu nước mưa
    n.tham(gach(28, 20), 221, 65); n.vat("bep", dat_len(hinh("jp:46"), (hinh("jp:41"), 0, 5)), 221, 61, 8); n.vat("cui", bo_co("e:tr:Cut_Wood_3"), 251, 56, 7); n.vat("lu", "e:tp:Brown_Barrel_1", 251, 84, 8)
    # bàn trà thấp sát cửa sổ
    n.tham(keo("jp:13", 90), 108, 97)
    n.vat("ghe-trai", "f:props/ghe-dau", 82, 86, 5); n.vat("ghe-phai", "f:props/ghe-dau", 134, 86, 5); n.vat("ban-tra", "jp:39", 108, 90, 10)
    # chõng tre với con mèo ngủ ké
    n.vat("chong", chong_tre(), 37, 128, 13); n.vat("meo", meo("tu", "ngu"), 47, 119, 0, 20)
    # chỗ vá lưới
    n.vat("ghe-luoi", "f:props/ghe-dau", 210, 104, 5); [n.vat("luoi", luoi_san(lo), 208, 128, 17, -14, khi=f"luoi{i}", rong=52) for i, lo in enumerate((6.5, 4.4, 2.6, 0))]
    n.vat("radio", dat_len(hinh("e:tr:Pier_Crates_1"), (hinh("f:props/room2-kv-dai"), 0, 7)), 178, 98, 7); n.vat("gio", dat_len(bo_co("e:tr:Basket_1"), (hinh("e:tr:Rope_1"), 0, 8)), 244, 112, 6); n.vat("ghe-k", "f:props/ghe-dau", 168, 126, 5)
    n.nguoi("tra", 134, 81, "trai", True); n.nguoi("luoi", 210, 101, "xuong", True); n.cho["ngoi"] = [82, 81, "phai", 1]; n.cho["ngoi2"] = [168, 121, "phai", 1]
    return n


def _ghep(*k):
    """mấy khúc sofa ghép sát nhau"""
    L = [hinh(x) for x in k]; h = max(i.height for i in L); o = Image.new("RGBA", (sum(i.width for i in L), h)); x = 0
    for i in L:
        o.alpha_composite(i, (x, h - i.height)); x += i.width
    return o


def xem(n, ten=None):
    """ảnh xem thử: có chủ nhà với mình đứng trong phòng"""
    im = n.im.copy(); A = ROOT / "art/final/anim"; L = [(q[3] + (q[6] or 0), q[1][0] if isinstance(q[1], list) else q[1], q[2], q[3]) for q in n.do]
    for k, v in n.cho.items():
        if k == "tranh" or len(v) < 4:
            continue
        loai = "shipper" if k.startswith("ngoi") else KHACH.get((n.ma, k), CHU[n.ma]); bo = ("-sit-down" if v[2] == "xuong" else "-sit-side") if v[3] else {"len": "-idle" if loai != "shipper" else "-idle-cycle", "xuong": "-idle-down"}.get(v[2], "-idle-side")
        f = Image.open(A / ("ga-nho/f5.png" if loai == "ga" else f"{loai}{bo}/f0.png")).convert("RGBA"); f = f.transpose(Image.FLIP_LEFT_RIGHT) if v[2] == "trai" else f; L.append((v[1] + (5.5 if v[3] else 0), f, v[0], v[1]))
    for _, f, cx, by in sorted(L, key=lambda q: q[0]):
        im.alpha_composite(f, (max(0, int(round(cx - f.width / 2))), max(0, int(by - f.height))))
    im.resize((im.width * 4, im.height * 4), Image.NEAREST).convert("RGB").save(ROOT / f"art/work/v22/soi/nha-{n.ma}.png")


KHACH = {("chi_mai_chung_cu", "bac-sau"): "ped-sau", ("be_na", "me"): "ped-girl", ("chu_nam_ga", "co-nam"): "ped-coba", ("chu_nam_ga", "khach"): "ped-uncle", ("chu_nam_ga", "khach2"): "ped-thao", ("chu_nam_ga", "ga-ngu"): "ga", ("chu_nam_ga", "ga-quay"): "ga", ("chu_nam_ga", "ga-cua"): "ga", ("chu_nam_ga", "ga-xuong"): "ga"}
CHU = {"ba_tu": "ped-batu", "be_na": "ped-bena", "lan_nguoi_yeu": "ped-lan", "chu_nam_ga": "ped-chunam", "chi_mai_chung_cu": "ped-chimai", "tu_rau": "ped-rau"}


def xuat():
    """tất cả đồ của mọi nhà xếp chung một tờ; nền mỗi nhà một ảnh"""
    OUT.mkdir(parents=True, exist_ok=True); ds = {k: f() for k, f in NHA.items()}; khoi, so = {}, {}
    for n in ds.values():
        for q in n.do:
            fr = q[1] if isinstance(q[1], list) else [q[1]]; w, h = fr[0].size; im = Image.new("RGBA", (w * len(fr), h))
            for i, f in enumerate(fr):
                im.alpha_composite(f, (i * w, 0))
            b = (im.size, im.tobytes()); khoi.setdefault(b, im); so[id(q)] = (b, w, h, len(fr))
    AW, x, y, cao, cho = 512, 0, 0, 0, {}
    for b, im in sorted(khoi.items(), key=lambda t: -t[1].height):
        if x + im.width > AW:
            x, y, cao = 0, y + cao + 1, 0
        cho[b] = (x, y); x += im.width + 1; cao = max(cao, im.height)
    to = Image.new("RGBA", (AW, y + cao + 1))
    for b, (X, Y) in cho.items():
        to.paste(khoi[b], (X, Y))
    to.save(OUT / "do.png", optimize=True); J = {}
    for k, n in ds.items():
        n.im.convert("RGB").save(OUT / (k + ".png"), optimize=True); xem(n); o = []
        for q in n.do:
            b, w, h, f = so[id(q)]; id_, _, cx, by, sau, rong, xl, khi = q
            if xl == 20:                                  # đồ nằm trên bàn, trên chõng: lớp ngay trên cái bàn đỡ nó, để ai đứng trước bàn không bị nó đè lên người
                ban = min((r[3] for r in n.do if r[4] and r[3] >= by and abs(r[2] - cx) <= so[id(r)][1] / 2 and (r[6] or 0) > -900), default=None); assert ban is not None, (k, id_); xl = round(ban - by + .5, 1)
            o.append([id_, *cho[b], w, h, f, round(cx), round(by), sau or 0, rong if rong is not None and not isinstance(rong, str) else w, xl or 0, khi or ""])
        J[k] = {"w": n.W, "h": n.H, "x0": n.X0, "x1": n.X1, "wb": n.WB, "fb": n.FB, "cua": list(n.cua), "do": o, "treo": n.treo, "cho": n.cho}
    (OUT / "nha.json").write_text(json.dumps(J, ensure_ascii=False, separators=(",", ":")), encoding="utf-8"); print("tờ đồ", to.size, {k: (n.im.size, len(n.do)) for k, n in ds.items()})


if __name__ == "__main__":
    xuat()
