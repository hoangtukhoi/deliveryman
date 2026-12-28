"""NPC theo dáng nhân vật LimeZu (Character Generator trong bộ Modern Interiors, đã mua; credit LimeZu bắt buộc).

Ghép lớp theo đúng thứ tự của bộ: thân -> mắt -> quần áo -> tóc -> phụ kiện, khung 16x32 như shipper
(make_shipper_limezu.py). Đồ Việt Nam bộ không có thì vẽ thêm bằng code: nón lá, đòn gánh.

Ra (cùng tên bộ cũ nên code game không đổi):
  anim/ped-<kind>-walk{,-down,-side}/f0..3 + sheet.png    kind: man, girl, nonla, vendor, uncle
  anim/ped-<kind>-idle{,-down,-side}/f0..5 + sheet.png    đứng thở nhún (hàng idle của LimeZu)
  people/ped-<kind>.png                                     ảnh đứng (mặt trước)
  anim/thief-{a,b}-run/{up,down,side}{0,1}.png, people/thief-{a,b}-fallen.png
Chạy:  python -X utf8 art/src/make_npcs_limezu.py
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
CG = Path("F:/moderninteriors-win/2_Characters/Character_Generator")
OUT = ROOT / "art/final"

H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
OUTL = H("3a3a50")
_cache = {}


def layer(path):
    if path not in _cache:
        _cache[path] = Image.open(CG / path).convert("RGBA")
    return _cache[path]


def sheet(body, eyes, outfit, hair=None, acc=()):
    parts = [f"Bodies/16x16/Body_{body:02d}.png", f"Eyes/16x16/Eyes_{eyes:02d}.png", f"Outfits/16x16/Outfit_{outfit}.png"]
    if hair:
        parts.append(f"Hairstyles/16x16/Hairstyle_{hair}.png")
    parts += [f"Accessories/16x16/Accessory_{a}.png" for a in acc]
    base = Image.new("RGBA", layer(parts[0]).size)
    for p in parts:
        im = layer(p)
        base.alpha_composite(im.crop((0, 0) + base.size) if im.size != base.size else im)
    return base


IDLE, WALK = 1, 2
R, U, L, D = 0, 1, 2, 3
PAD = 10  # lề để vẽ nón, đòn gánh tràn ra ngoài khung 16


def frame(sh, row, i):
    f = Image.new("RGBA", (16 + 2 * PAD, 32 + PAD))
    f.alpha_composite(sh.crop((i * 16, row * 32, i * 16 + 16, row * 32 + 32)), (PAD, PAD))
    return f


def head(f):
    """(cx, top): giữa đầu và đỉnh đầu."""
    a = f.getchannel("A").load()
    top = next(y for y in range(f.height) if any(a[x, y] for x in range(f.width)))
    xs = [x for y in range(top, top + 6) for x in range(f.width) if a[x, y]]
    return (min(xs) + max(xs) + 1) // 2, top


STRAW = [H("f3dfa6"), H("ddbb74"), H("b88d4a")]


def non_la(f, a, pa, dirn):
    """Nón lá: chóp nhọn, vành rộng 19 px, đè lên tóc. a: đầu đo trên hình gốc của chính khung này."""
    cx, top = a
    px = f.load()
    apex, base = top - 3, top + 5
    for y in range(apex, base + 1):
        hw = round((y - apex) * 9.5 / (base - apex))
        for x in range(cx - hw, cx + hw + 1):
            edge = x in (cx - hw, cx + hw) or y == base
            if edge:
                c = OUTL
            else:
                rel = (x - (cx - hw)) / max(1, 2 * hw)
                c = STRAW[0] if rel < .4 else STRAW[1] if rel < .78 else STRAW[2]
                if y == base - 1:
                    c = STRAW[2]
            px[x, y] = c
    px[cx, apex] = OUTL
    return f


POLE, BASKET = [H("8a5a32"), H("6b4426")], [H("d8a85a"), H("a8743a"), H("7a5028")]


def don_ganh(f, a, pa, dirn):
    """Đòn gánh trên vai, hai thúng treo hai đầu.
    pa: mốc cố định của cả bộ đứng yên (LimeZu nhấc đầu 1 px khi thở, nhưng thúng nặng thì không nảy theo).
    Quay mặt ra trước thì đòn gánh nằm sau đầu, không vẽ đè ngang mặt."""
    cx, top = pa
    px = f.load()
    sy = top + 10  # ngang vai (cùng chỗ cũ: chóp nón + 13)
    behind = dirn in (D, R)  # mặt trước, mặt ngang: nằm sau đầu
    for x in range(cx - 15, cx + 16):
        for y, c in ((sy, POLE[0]), (sy + 1, POLE[1])):
            if behind and px[x, y][3] > 0:
                continue
            px[x, y] = c
    for bx in (cx - 13, cx + 13):
        for y in range(sy + 2, sy + 6):   # dây
            px[bx - 2, y] = OUTL; px[bx + 2, y] = OUTL
        for y in range(sy + 6, sy + 12):  # thúng
            w = 4 if y < sy + 11 else 3
            for x in range(bx - w, bx + w + 1):
                e = x in (bx - w, bx + w) or y in (sy + 6, sy + 11)
                px[x, y] = OUTL if e else BASKET[0 if (x + y) % 3 else 1] if y < sy + 8 else BASKET[2]
    return f


def trim(frames):
    boxes = [f.getbbox() for f in frames]
    top, bot = min(b[1] for b in boxes), max(b[3] for b in boxes)
    c = frames[0].width // 2
    half = max(max(c - b[0], b[2] - c) for b in boxes)
    return [f.crop((c - half, top, c + half, bot)) for f in frames]


def save_set(d, frames):
    d.mkdir(parents=True, exist_ok=True)
    for old in d.glob("*.png"):
        old.unlink()
    for i, f in enumerate(frames):
        f.save(d / f"f{i}.png")
    w, h = frames[0].size
    s = Image.new("RGBA", (w * len(frames), h))
    for i, f in enumerate(frames):
        s.alpha_composite(f, (i * w, 0))
    s.save(d / "sheet.png")
    (d / "sheet.json").write_text('{"w": %d, "h": %d, "n": %d}' % (w, h, len(frames)))


def walk_frames(sh, dirn, deco):
    w = [frame(sh, WALK, dirn * 6 + i) for i in range(6)]
    fr = [w[1], frame(sh, IDLE, dirn * 6), w[4], w[3]]   # f1 = đứng yên
    for f in fr:
        a = head(f)   # đang đi: đòn gánh nhún theo bước chân
        for fn in deco:
            fn(f, a, a, dirn)
    return fr


PEDS = {
    # kind: (thân, mắt, quần áo, tóc, phụ kiện, vẽ thêm)
    "man": (2, 1, "01_02", "01_07", (), ()),
    "girl": (2, 1, "08_01", "09_07", (), ()),
    "nonla": (7, 1, "23_01", "15_04", (), (non_la,)),
    "vendor": (1, 1, "18_01", "09_04", (), (non_la, don_ganh)),
    "uncle": (4, 1, "05_05", "02_05", ("12_Mustache_01",), ()),
}

def idle_frames(sh, dirn, deco):
    fr = [frame(sh, IDLE, dirn * 6 + i) for i in range(6)]
    pa = head(fr[0])  # đứng yên: đòn gánh, thúng giữ nguyên chỗ, chỉ nón nhún theo đầu
    for f in fr:
        a = head(f)
        for fn in deco:
            fn(f, a, pa, dirn)
    return fr


for kind, (b, e, o, h, acc, deco) in PEDS.items():
    sh = sheet(b, e, o, h, acc)
    sets = {"walk": walk_frames(sh, U, deco), "walk-down": walk_frames(sh, D, deco), "walk-side": walk_frames(sh, R, deco),
            "idle": idle_frames(sh, U, deco), "idle-down": idle_frames(sh, D, deco), "idle-side": idle_frames(sh, R, deco)}
    allf = trim([f for v in sets.values() for f in v])   # cùng một khung cho mọi hướng, đi lẫn đứng
    k = 0
    for suf, v in sets.items():
        save_set(OUT / f"anim/ped-{kind}-{suf}", allf[k:k + len(v)])
        k += len(v)
    allf[5].save(OUT / f"people/ped-{kind}.png")
    print(kind, allf[0].size)

THIEVES = {
    "thief-a": (3, 1, "30_01", "01_07", ("07_Bataclava_01",)),
    "thief-b": (2, 1, "16_03", "05_07", ("04_Snapback_01",)),
}
for n, (b, e, o, h, acc) in THIEVES.items():
    sh = sheet(b, e, o, h, acc)
    run = {}
    for dn, dirn in (("up", U), ("down", D), ("side", R)):
        run[dn] = [frame(sh, WALK, dirn * 6 + 1), frame(sh, WALK, dirn * 6 + 4)]
    allf = trim([f for v in run.values() for f in v])
    d = OUT / f"anim/{n}-run"
    d.mkdir(parents=True, exist_ok=True)
    k = 0
    for dn in run:
        for i in range(2):
            allf[k].save(d / f"{dn}{i}.png"); k += 1
    lying = frame(sh, IDLE, D * 6).rotate(90, expand=True)   # ngã ngửa ra đất
    lying.crop(lying.getbbox()).save(OUT / f"people/{n}-fallen.png")
    print(n, allf[0].size)
