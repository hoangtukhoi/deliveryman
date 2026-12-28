"""CSGT, trật tự đô thị, công nhân làm đường theo dáng LimeZu (Character Generator trong Modern Interiors, đã mua;
credit LimeZu ở màn hình chính). Cùng cách với make_npcs_limezu.py: ghép thân -> mắt -> quần áo -> tóc -> mũ,
rồi nhuộm lại cho đúng đồng phục Việt Nam (áo vàng quần xanh CSGT, áo cam phản quang công nhân).
Tay cầm gậy, cờ, mũ bảo hộ, bàn biên bản vẽ thêm bằng code / ghép đồ Interiors.

Ra (cùng tên cũ) art/final/people/, mỗi tư thế thêm <tên>-idle.png: 6 khung đứng thở nằm ngang:
  cop-baton.png   CSGT mặt trước, tay phải chĩa gậy trắng sọc đỏ (game flipX để chỉ về phía người chơi)
  cop-stop.png    CSGT giơ tay ra hiệu dừng
  cop-desk.png    CSGT ngồi bàn lập biên bản
  police-stand.png, police-whistle.png, police.png (+json)   trật tự đô thị (bán hàng rong)
  worker-go.png   công nhân cầm cờ xanh chìa ra (cho đi)
  worker-stop.png công nhân giơ cờ đỏ (dừng)
Chạy: python -X utf8 art/src/make_cops_workers_limezu.py"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
CG = Path("F:/moderninteriors-win/2_Characters/Character_Generator")
SING = Path("F:/moderninteriors-win/1_Interiors/16x16/Theme_Sorter_Singles")
OUT = ROOT / "art/final/people"

H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
INK = H("3a3a50")
SKIN = [H("ffcbb0"), H("f6ae9f")]
PAD = 12


def L(p):
    return Image.open(CG / p).convert("RGBA")


FI = 0  # khung đứng thở thứ mấy (0..5) trong hàng idle của LimeZu


def front(im):
    """khung đứng yên quay mặt xuống (hàng 1, hướng 3), khung FI."""
    x = (18 + FI) * 16
    return im.crop((x, 32, x + 16, 64))


def lum(c):
    return .3 * c[0] + .59 * c[1] + .11 * c[2]


def ramp3(layer, region, tones):
    """Nhuộm các điểm không phải nét viền trong vùng region(x, y) theo 3 tông sáng/vừa/tối."""
    px = layer.load()
    pts = [(x, y) for y in range(layer.height) for x in range(layer.width)
           if px[x, y][3] and lum(px[x, y]) > 80 and region(x, y)]
    if not pts:
        return
    ls = [lum(px[p]) for p in pts]
    lo, hi = min(ls), max(ls)
    for p, l in zip(pts, ls):
        t = (l - lo) / max(1, hi - lo)
        px[p] = tones[0] if t > .66 else tones[1] if t > .33 else tones[2]


def person(body, outfit, hair, hat=None, shirt=None, pants=None, hatfn=None):
    f = Image.new("RGBA", (16 + 2 * PAD, 32))
    base = front(L(f"Bodies/16x16/Body_{body:02d}.png"))
    for p in ("Eyes/16x16/Eyes_01.png",):
        base.alpha_composite(front(L(p)))
    o = front(L(f"Outfits/16x16/Outfit_{outfit}.png"))
    if shirt:
        ramp3(o, lambda x, y: y <= 26, shirt)
    if pants:
        ramp3(o, lambda x, y: y >= 27, pants)
    base.alpha_composite(o)
    if hair:
        base.alpha_composite(front(L(f"Hairstyles/16x16/Hairstyle_{hair}.png")))
    if hat:
        h = front(L(f"Accessories/16x16/Accessory_{hat}.png"))
        if hatfn:
            hatfn(h)
        base.alpha_composite(h)
    f.alpha_composite(base, (PAD, 0))
    return f


def recolor_police_hat(crown, band, visor, badge):
    def fn(h):
        px = h.load()
        for y in range(h.height):
            for x in range(h.width):
                r, g, b, a = px[x, y]
                if not a:
                    continue
                c = (r, g, b)
                if c in ((235, 228, 242), (186, 210, 224), (164, 187, 213)):
                    px[x, y] = badge[0] if c == (235, 228, 242) else badge[1]
                elif c == (58, 58, 80):
                    continue
                elif y <= 14:
                    px[x, y] = crown[0] if c == (108, 110, 133) else crown[1] if c in ((86, 89, 114), (139, 139, 171)) else crown[2]
                elif y == 15:
                    px[x, y] = band
                elif y == 16:
                    px[x, y] = visor[0] if c == (108, 110, 133) else visor[1]
                else:
                    px[x, y] = (0, 0, 0, 0)  # LimeZu kéo vành mũ xuống tới mắt: cắt bớt cho thấy mặt
    return fn


def put(f, x, y, c):
    if 0 <= x < f.width and 0 <= y < f.height:
        f.putpixel((x, y), c)


def drop_hand(f):
    """xoá bàn tay phải (bên phải khung) để vẽ tay giơ ra."""
    for y in range(24, 28):
        for x in (PAD + 14, PAD + 15):
            put(f, x, y, (0, 0, 0, 0))


def arm_out(f, sleeve):
    """tay phải dang ngang tầm ngực, trả về toạ độ bàn tay."""
    drop_hand(f)
    x0, y0 = PAD + 14, 23
    for x in range(x0, x0 + 4):
        put(f, x, y0 - 1, INK); put(f, x, y0, sleeve); put(f, x, y0 + 1, sleeve); put(f, x, y0 + 2, INK)
    hx = x0 + 4
    put(f, hx, y0 - 1, INK); put(f, hx, y0, SKIN[0]); put(f, hx, y0 + 1, SKIN[1]); put(f, hx, y0 + 2, INK)
    put(f, hx + 1, y0, INK); put(f, hx + 1, y0 + 1, INK)
    return hx, y0


def arm_up(f, sleeve):
    """tay phải giơ thẳng lên cạnh đầu, trả về toạ độ bàn tay."""
    drop_hand(f)
    x0 = PAD + 15
    for y in range(17, 25):
        put(f, x0 - 1, y, INK); put(f, x0, y, sleeve); put(f, x0 + 1, y, sleeve); put(f, x0 + 2, y, INK)
    for y in (14, 15, 16):
        put(f, x0 - 1, y, INK); put(f, x0, y, SKIN[0]); put(f, x0 + 1, y, SKIN[0 if y < 16 else 1]); put(f, x0 + 2, y, INK)
    put(f, x0, 13, INK); put(f, x0 + 1, 13, INK)
    return x0, 14


def baton(f, hx, hy):
    """gậy chỉ huy trắng sọc đỏ chĩa chéo lên."""
    for i in range(8):
        x, y = hx + 1 + i, hy - i // 2
        c = (250, 250, 250, 255) if (i // 2) % 2 == 0 else (220, 52, 52, 255)
        put(f, x, y, c)
        put(f, x, y - 1, INK)
        put(f, x, y + 1, INK)
    put(f, hx + 9, hy - 4, INK)


def flag(f, top_x, top_y, stick_len, col, dark, side=1):
    for y in range(top_y, top_y + stick_len):
        put(f, top_x, y, (120, 84, 50, 255))
    for j in range(5):
        for i in range(1, 8):
            x = top_x + side * i
            edge = j in (0, 4) or i == 7
            put(f, x, top_y + j, INK if edge else (col if j < 3 else dark))


def hard_hat(f):
    a = f.getchannel("A").load()
    top = next(y for y in range(f.height) if any(a[x, y] for x in range(f.width)))
    Y, O, D = H("ffd23c"), H("f0a020"), H("b86a14")
    cx0, cx1 = PAD + 1, PAD + 14
    for y in range(top - 2, top + 5):
        k = y - (top - 2)
        inset = max(0, 3 - k)
        for x in range(cx0 + inset, cx1 + 1 - inset):
            edge = x in (cx0 + inset, cx1 - inset) or y == top - 2
            put(f, x, y, INK if edge else (Y if x < (cx0 + cx1) // 2 - 1 else O))
    for x in range(cx0 - 1, cx1 + 2):  # vành mũ
        put(f, x, top + 5, INK if x in (cx0 - 1, cx1 + 1) else D)
        put(f, x, top + 6, INK)
    put(f, cx0 + 4, top, (255, 246, 190, 255))
    put(f, (cx0 + cx1) // 2, top - 1, O); put(f, (cx0 + cx1) // 2, top, D)


def trim(f):
    return f.crop(f.getbbox())


def sym_trim(fs):
    """cắt sát chung cho cả loạt khung, giữ thân người ở giữa khung (pivot đáy-giữa của game)."""
    bs = [f.getbbox() for f in fs]
    c = PAD + 8
    half = max(max(c - b[0], b[2] - c) for b in bs)
    top, bot = min(b[1] for b in bs), max(b[3] for b in bs)
    return [f.crop((c - half, top, c + half, bot)) for f in fs]


def frames6(make):
    """gọi make() cho 6 khung đứng thở của LimeZu."""
    global FI
    out = []
    for FI in range(6):
        out.append(make())
    FI = 0
    return out


def save_pose(name, fs):
    """khung 0 -> people/<name>.png (như cũ); cả 6 khung nằm ngang -> people/<name>-idle.png (game cho nhún)."""
    fs[0].save(OUT / f"{name}.png")
    w, h = fs[0].size
    st = Image.new("RGBA", (w * len(fs), h))
    for i, f in enumerate(fs):
        st.alpha_composite(f, (i * w, 0))
    st.save(OUT / f"{name}-idle.png")


# ---------- CSGT ----------
KHAKI = [H("f2d77a"), H("d9b650"), H("a8843a")]
OLIVE = [H("5e6b3a"), H("49542c"), H("343d20")]
csgt_hat = recolor_police_hat([H("ecd27a"), H("cfb052"), H("9c7f38")], H("b8322c"), [H("3e4630"), H("2c3222")],
                              [H("ffe066"), H("d8a030")])


def csgt():
    return person(2, "09_01", "01_07", "06_Policeman_Hat_01", KHAKI, OLIVE, csgt_hat)


def cop_baton():
    f = csgt()
    hx, hy = arm_out(f, KHAKI[1])
    baton(f, hx, hy)
    return f


def cop_stop():
    f = csgt()
    arm_up(f, KHAKI[1])
    return f


save_pose("cop-baton", sym_trim(frames6(cop_baton)))
save_pose("cop-stop", sym_trim(frames6(cop_stop)))

# ngồi bàn lập biên bản: nửa người sau bàn gỗ, giấy trắng + bút
desk = Image.open(SING / "12_Kitchen_Singles/Kitchen_Singles_310.png").convert("RGBA")
desk = desk.crop(desk.getbbox())
top = desk.crop((0, 0, desk.width, 11))  # chỉ lấy mặt bàn, chân vẽ lại cho thấp
desk = Image.new("RGBA", (top.width, 17))
desk.alpha_composite(top)
for lx in (2, top.width - 5):
    for y in range(11, 17):
        for x in (lx, lx + 1, lx + 2):
            put(desk, x, y, INK if x != lx + 1 else (150, 92, 52, 255))
def cop_desk():
    cop = csgt()
    cv = Image.new("RGBA", (desk.width, 19 + desk.height))
    cv.alpha_composite(cop.crop((PAD - 2, 6, PAD + 18, 31)), ((desk.width - 20) // 2, 0))
    cv.alpha_composite(desk, (0, cv.height - desk.height))
    dy = cv.height - desk.height + 1
    for y in range(dy, dy + 6):
        for x in range(5, 14):
            put(cv, x, y, INK if x in (5, 13) or y in (dy, dy + 5) else (250, 250, 250, 255))
    for x in range(7, 12):
        put(cv, x, dy + 2, (160, 160, 180, 255))
    put(cv, 19, dy + 1, INK); put(cv, 20, dy + 2, (40, 60, 160, 255)); put(cv, 21, dy + 3, INK)
    return cv


ds = frames6(cop_desk)
b0 = ds[0].getbbox()
bb = (min(d.getbbox()[0] for d in ds), min(d.getbbox()[1] for d in ds), max(d.getbbox()[2] for d in ds), b0[3])
save_pose("cop-desk", [d.crop(bb) for d in ds])

# ---------- trật tự đô thị: mũ trắng, áo vàng nhạt, quần xanh ----------
LIGHT = [H("f6efc4"), H("dcd29a"), H("b0a670")]
GREEN = [H("4f7a48"), H("3d6038"), H("2c4528")]
ttdt_hat = recolor_police_hat([H("fafafa"), H("dcdce6"), H("b4b4c4")], H("3d6038"), [H("2c4528"), H("223620")],
                              [H("ffe066"), H("d8a030")])


def ttdt():
    return person(4, "09_01", "02_05", "06_Policeman_Hat_01", LIGHT, GREEN, ttdt_hat)


stand = sym_trim([ttdt()])[0]
stand.save(OUT / "police-stand.png")
f = ttdt()
arm_up(f, LIGHT[1])
put(f, PAD + 7, 22, (230, 230, 230, 255))  # còi
wh = sym_trim([f])[0]
wh.save(OUT / "police-whistle.png")
fw, fh = max(stand.width, wh.width), max(stand.height, wh.height)
sh = Image.new("RGBA", (fw * 2, fh))
sh.alpha_composite(stand, ((fw - stand.width) // 2, fh - stand.height))
sh.alpha_composite(wh, (fw + (fw - wh.width) // 2, fh - wh.height))
sh.save(OUT / "police.png")
meta = json.loads((OUT / "police.json").read_text(encoding="utf-8"))
meta["frame_size"], meta["anchor"] = [fw, fh], [fw // 2, fh - 1]
(OUT / "police.json").write_text(json.dumps(meta, ensure_ascii=False, indent=2), encoding="utf-8")

# ---------- công nhân: mũ bảo hộ, áo cam sọc phản quang, quần jean ----------
ORANGE = [H("ff9a3c"), H("ec6e1c"), H("b44c12")]
JEAN = [H("4a5f8a"), H("3a4a70"), H("2a3654")]


def worker():
    f = person(3, "09_01", "01_07", None, ORANGE, JEAN)
    hard_hat(f)
    for x in range(PAD + 2, PAD + 14):  # sọc phản quang ngang bụng
        if f.getpixel((x, 25))[3] and lum(f.getpixel((x, 25))) > 80:
            put(f, x, 25, H("e6eef2"))
    return f


def worker_go():
    f = worker()
    hx, hy = arm_out(f, ORANGE[1])
    flag(f, hx + 1, hy - 6, 9, H("3cc45a"), H("238a3c"))
    return f


def worker_stop():
    f = worker()
    hx, hy = arm_up(f, ORANGE[1])
    flag(f, hx + 1, hy - 8, 10, H("e8403a"), H("a82824"))
    return f


save_pose("worker-go", sym_trim(frames6(worker_go)))
save_pose("worker-stop", sym_trim(frames6(worker_stop)))

for n in ("cop-baton", "cop-stop", "cop-desk", "police-stand", "police-whistle", "worker-go", "worker-stop"):
    print(n, Image.open(OUT / f"{n}.png").size)
