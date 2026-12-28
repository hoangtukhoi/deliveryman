"""Mèo bản 2.0: vẽ lại từng điểm ảnh ở đúng cỡ trong game (26 x 26), không thu nhỏ ảnh Gemini nữa nên nét sắc.

Chạy:  python -X utf8 art/src/make_cats_v20.py [--final]    (không có --final: chỉ ra ảnh xem trước ở art/work/v20/cat)
Ra: props/catw-<mã>.png (42 khung: đi ngang nhìn trái, đi xuống, đi lên, ngồi, liếm lông, ngủ, cúi ăn; mỗi hàng 6 khung)
    props/catc-<mã>.png (y vậy, đeo vòng cổ đỏ + chuông), props/room2-meo-<mã>.png (1 khung ngồi)
Dáng vẽ bằng chữ ở dưới, 10 con dùng chung dáng, khác nhau ở bảng màu + hoa văn (theo màu lông bộ ảnh Gemini bản 1.9).

Chữ:  # viền   x viền trong (nhạt hơn)   o lông   l lông sáng   d lông tối   s vằn   S vằn chỗ tối
      f giữa mặt   w mõm   W ngực/bụng   v ngực tối   g chân   G chân phía xa   p bàn chân   P bàn chân phía xa
      a tai   r trong tai   y đuôi   Y vằn đuôi   t chóp đuôi   e con ngươi   i tròng mắt   h đốm sáng trong mắt
      n mũi   m miệng   q lưỡi   c vòng cổ   C vòng cổ tối   B chuông   z mí mắt nhắm   k vằn trên đầu
"""
import sys
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
FIN, OUT = ROOT / "art/final/props", ROOT / "art/work/v20/cat"
N = 26


def blank():
    return [["."] * N for _ in range(N)]


def put(c, art, x, y):
    """dán một mẩu chữ vô khung; '.' = bỏ qua, '_' = xoá trắng"""
    for j, row in enumerate(art.strip("\n").split("\n")):
        for i, ch in enumerate(row):
            if ch != "." and 0 <= x + i < N and 0 <= y + j < N:
                c[y + j][x + i] = "." if ch == "_" else ch
    return c


def mir(half):
    """vẽ nửa trái, lật ra nửa phải (đối xứng chẵn)"""
    return "\n".join(r + r[::-1] for r in half.strip("\n").split("\n"))


# ---------------------------------------------------------------- đi ngang (nhìn trái)
SIDE_HEAD = """
...#.....#...
..#a#...#a#..
..#aa#.#ara#.
..#aaooarra#.
.#okokookaoo#
.#okokookooo#
#ooooooooosso
#uEEuooooooo#
#uheuoooosso#
nwiiuoooooo#.
#wwwwuooosso#
.#mwwwoooo##.
..#######....
"""
SIDE_BODY = """
...##########....
.##lollollollo#..
#coosoosoosooso#.
#ccoosoosoosoos##
#cccosoosoosooso#
#ooocooosooosoo#.
#Woojjjjjjjooooo#
#WWojjjjjjjooooo#
"""
TAIL = ["""
..##.
.#tt#
.#tt#
#YY#.
#yy#.
#YY#.
.#yy#
.#YY#
#yy#.
yy#..
""", """
...##.
..#tt#
..#tt#
.#YY#.
#yy#..
#YY#..
.#yy#.
.#YY#.
#yy#..
yy#...
""", """
.##..
#tt#.
#tt#.
#YY#.
.#yy#
.#YY#
.#yy#
.#YY#
#yy#.
yy#..
"""]
# nửa dưới (bụng + 4 chân), y = 19..25
LOW = ["""
....#ggWWvddddddoogggg#...
....#gg##########Sgggg#...
...#ggg#GG#..#GGG#ggg#....
..#ggg##GG#..#GG##ggg#....
..#gg#.#GG#.#GG#..#gg#....
.#ppp#.#PP#.#PPP#.#ppp#...
..###...##...###...###....
""", """
....#gggWWvdddddoogggg#...
....#ggg########Sgggg#....
....#gg#GG#.#GGG##ggg#....
...#ggg#GG#.#GG#..#gg#....
...#gg#.#GG##GG#..#ggg#...
..#ppp#.#PP##PPP#..#ppp#..
...###...##..###....###...
""", """
....#ggggWWvddddoogggg#...
....#gggg########Sggg#....
.....#ggGG#..#GGG#gggg#...
.....#gg#G#..#GG#.##gg#...
....#gg##GG#.#GG#..#ggg#..
...#ppp##PP#.#PP#...#pp#..
....###..##...##.....##...
""", """
....#ggggWWvddddoogggg#...
....#gggg#######Sgggg#....
....#GGgg#...#GG#gggg#....
...#GG#gg#...#GG##ggg#....
..#GGG#ggg#...#GG##gg#....
..#PP#.#pp#...#PP#ppp#....
...##...##.....##.###.....
""", """
....#ggggWWvddddoogggg#...
....#GGgg######Sggggg#....
...#GGG#gg#..#GG#gggg#....
...#GG##gg#...#GGggg#.....
..#GG#.#ggg#..#GGgg#......
.#PPP#..#pp#...#Pppp#.....
..###....##.....####......
""", """
....#gggWWvdddddoogggg#...
....#ggG########Sgggg#....
....#gg#GG#..#GG#gggg#....
...#ggg##GG#.#GG##ggg#....
...#gg#..#GG##GG#.#gg#....
..#ppp#..#PP##PP#.#ppp#...
...###....##..##...###....
"""]


def side(k):
    c = blank()
    bob = (0, 0, 1, 0, 0, 1)[k]
    put(c, TAIL[(0, 1, 1, 0, 2, 2)[k]], 20, 4 + bob)
    put(c, SIDE_BODY, 5, 11 + bob)
    put(c, LOW[k], 0, 19)
    put(c, SIDE_HEAD, 0, 4 + bob)
    neck(c, bob)
    return c


def neck(c, bob):
    """vòng cổ viền theo mép dưới đầu; không đeo vòng thì là bóng đổ của đầu"""
    for x, y in ((13, 14), (12, 15), (13, 15), (11, 16), (10, 16), (9, 16), (8, 17), (7, 17)):
        if c[y + bob][x] not in ".#":
            c[y + bob][x] = "c"
    put(c, "BB\nBB", 5, 17 + bob)


# ---------------------------------------------------------------- mặt trước (đi xuống, ngồi, liếm lông), nửa trái
FACE = """
.##....
.#a#...
.#ra#..
.#rra##
.#aokof
#oookof
#oooouf
#oEEuuf
#uheuuf
#siiuww
#oouwwn
#ssuwwv
.#oowww
..#####
"""
BACKHEAD = """
.##....
.#a#...
.#aa#..
.#aaa##
.#aokok
#oookok
#oooook
#oooooo
#sooook
#oooooo
#ssoooo
.#ooooo
..#####
"""


def face(c, x, y, eyes=None):
    put(c, mir(FACE), x, y)
    if eyes == "z":      # nhắm mắt
        for ex in (2, 10):
            put(c, "oo\nzz\noo", x + ex, y + 7)
    else:
        for ex in (2, 10):
            put(c, "he", x + ex, y + 8)
    return c


# ---------------------------------------------------------------- đi xuống / đi lên
CHEST = """
...#ccc
...#occ
..#ooWW
..#ooWW
..#ooWW
"""
RUMP = """
...#ccc
..#osll
..#osoo
..#oooo
..#osoo
..#osoo
..#oooo
"""
STEP = ["""
.#gg#vvvv#g#..
.#gg######pp#.
.#gg#......#..
.#pp#.........
..##..........
""", """
.#gg#vvvv#gg#.
.#gg#.##.#gg#.
.#gg#....#pp#.
.#pp#.....##..
..##..........
""", """
.#gg#vvvv#gg#.
.#gg#.##.#gg#.
.#gg#....#gg#.
.#pp#....#pp#.
..##......##..
"""]
TAIL_D = ["""
..##..
.#tt#.
.#tt#.
.#YY#.
..#yy#
..#YY#
.#yy#.
""", """
...##.
..#tt#
..#tt#
..#YY#
..#yy#
..#YY#
.#yy#.
""", """
.##...
#tt#..
#tt#..
.#YY#.
..#yy#
..#YY#
.#yy#.
"""]
TAIL_U = ["""
.......##.
......#tt#
......#tt#
.....#YY#.
....#yy#..
...#YY#...
..#yy#....
..#YY#....
...##.....
""", """
........##.
.......#tt#
.......#tt#
......#YY#.
.....#yy#..
...##YY#...
..#yyy#....
..#YY#.....
...##......
""", """
......##..
.....#tt#.
.....#tt#.
.....#YY#.
....#yy#..
...#YY#...
..#yy#....
..#YY#....
...##.....
"""]


def flipx(art):
    return "\n".join(r[::-1] for r in art.strip("\n").split("\n"))


def down(k):
    c = blank()
    bob = (1, 0, 0, 1, 0, 0)[k]
    put(c, TAIL_D[(0, 1, 1, 0, 2, 2)[k]], 11, 0 + bob)
    put(c, mir(CHEST), 6, 17)
    put(c, STEP[k % 3] if k < 3 else flipx(STEP[k % 3]), 6, 21)
    face(c, 6, 4 + bob)
    put(c, "BB\nBB", 12, 19 + bob)
    return c


def up(k):
    c = blank()
    bob = (1, 0, 0, 1, 0, 0)[k]
    leg = (STEP[k % 3] if k < 3 else flipx(STEP[k % 3])).replace("v", "d").replace("p", "g")
    put(c, mir(BACKHEAD), 6, 2 + bob)
    put(c, mir(RUMP), 6, 14 + bob)
    put(c, leg, 6, 21)
    put(c, TAIL_U[(0, 1, 1, 0, 2, 2)[k]], 11, 12 + bob)
    return c


# ---------------------------------------------------------------- ngồi / liếm lông
SITB = """
...#cccc
...#occc
..#oWWWW
..#ooWWW
.#sooWWW
.#ooooWW
.#soooWW
#ooo#ogx
#soj#ggx
#ppp#pp#
.#######
"""
TAIL_S = ["""
..##..
.#tt#.
.#tt#.
.#YY#.
..#yy#
..#YY#
..#yy#
.#YY#.
#yy#..
YY#...
##....
""", """
...##.
..#tt#
..#tt#
..#YY#
..#yy#
..#YY#
..#yy#
.#YY#.
#yy#..
YY#...
##....
""", """
.##...
#tt#..
#tt#..
.#YY#.
..#yy#
..#YY#
..#yy#
.#YY#.
#yy#..
YY#...
##....
"""]
PAWUP = """
.###.
#ppp#
#ppp#
.#gg#
.#ggx
..xgg
"""


def sitting(c, tail):
    put(c, TAIL_S[tail], 18, 14)
    put(c, mir(SITB), 3, 15)
    return c


def sit(k):
    c = sitting(blank(), (0, 1, 1, 0, 2, 2)[k])
    face(c, 4, 2, "z" if k == 4 else None)
    put(c, "BB\nBB", 10, 17)
    return c


def lick(k):
    c = sitting(blank(), 0)
    d = (0, 1, 2, 1, 2, 0)[k]
    face(c, 4, 2 + (d > 0), None if d == 0 else "z")
    put(c, PAWUP, 7, (16, 13, 12)[d])
    if d == 1:
        put(c, "qq", 11, 14)
    return c


# ---------------------------------------------------------------- ngủ
SLEEP_B = """
.....######......
...##lollol##....
..#osoosooosl#...
.#oosoosooosoo#..
#ooosoosooosooo#.
#ooosooooooosoo#.
#oooooooooooooso#
#oooooooooooooso#
#oooooooooooooos#
#ooooxxxooooooo#.
##xxxyyYYyyooos#.
#yyYYyyYYyyYYy#..
#tYYyyYYyyYYy#...
.############....
"""
SLEEP_H = """
...#.....#...
..#a#...#a#..
..#aa###ara#.
.#aaokfkarra#
.#okokfkokaa#
#oooouuuoooo#
#ooouuuuuooo#
#oouuuuuuuos#
#ozzuuuuzzos#
#oouwwwwuooo#
.#owwnnwwoos#
.##wwwwwwoo##.
.#ppp##ppp##..
..###..###....
"""


def sleep(k):
    c = blank()
    up1 = k in (2, 3, 4)
    put(c, SLEEP_B, 9, 12)
    if up1:              # thở: lưng nhô lên 1 điểm
        put(c, ".....######......\n...##lollol##....\n..#ollollooll#...\n.#oosoosooosoo#..", 9, 11)
    put(c, SLEEP_H, 0, 12)
    return c


# ---------------------------------------------------------------- cúi ăn
EAT_BODY = """
.........#######.....
......###lolloll##...
...###ollosoosooso#..
..#lolsoosoosoosoos##
.#ooosoosoosoosooso#.
#oooosoosoosoosooso#.
#oooooooosoooooooo#..
#oooooooooooooooooo#.
"""
EAT_LOW = """
.....#gggdddddddoogggg#...
.....#ggg########ggggg#...
.....#ggg#GG#..#GG#ggg#...
.....#ggg#GG#..#GG#ggg#...
.....#ggg#GG#..#GG#ggg#...
.....#ppp#PP#..#PP#ppp#...
......###.##....##.###....
"""


def eat(k):
    c = blank()
    j = (0, 1, 0, 1, 0, 1)[k]
    put(c, TAIL[(0, 0, 1, 1, 2, 2)[k]], 20, 5)
    put(c, EAT_BODY.replace("s", "o"), 3, 12)
    for y in range(14, 18):        # vằn thẳng hàng
        for x in (11, 14, 17):
            if c[y][x] == "o":
                c[y][x] = "s"
    put(c, EAT_LOW, 0, 19)
    h = SIDE_HEAD.replace("#uEEuooooooo#", "#uuuuooooooo#").replace("#uheuoooosso#", "#uzzuoooosso#").replace("nwiiuoooooo#.", "nwwuuoooooo#.")
    put(c, h, 0, 12 + j)
    return c


# ---------------------------------------------------------------- màu
def hexc(s):
    return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def pal(base, light, dark, line, chest=None, chest2=None, mask=None, lid=None, flank=None, blaze=None, collar=None, stripe=None, stripe2=None, muzzle="fff4dc", muz2="ecd2a8", paw=None, paw2=None, tip=None, ear="f0909a",
        eye="2a1626", iris=None, hi="ffffff", face=None, head=None, leg=None, leg2=None, tail=None, tailb=None, earc=None, nose="e8707c", mouth=None, inner=None, body=None):
    p = {}
    p["#"] = line; p["x"] = inner or dark
    p["o"] = base; p["l"] = light; p["d"] = dark
    p["s"] = stripe or base; p["S"] = stripe2 or stripe or dark; p["k"] = stripe or head or base
    p["f"] = blaze or p["k"]; p["w"] = muzzle; p["W"] = chest or muzzle; p["v"] = muz2; p["u"] = mask or base; p["E"] = lid or eye; p["j"] = flank or base
    p["g"] = leg or base; p["G"] = leg2 or dark; p["p"] = paw or muzzle; p["P"] = paw2 or muz2
    p["a"] = earc or base; p["r"] = ear; p["y"] = tail or base; p["Y"] = tailb or stripe or tail or base; p["t"] = tip or muzzle
    p["e"] = eye; p["i"] = iris or eye; p["h"] = hi; p["n"] = nose; p["m"] = mouth or line; p["q"] = "f06a7a"; p["z"] = line
    p["c"] = collar or dark; p["C"] = dark; p["B"] = "ffd652" if collar else chest or muzzle
    return {k: hexc(v) for k, v in p.items()}


CATS = {
    "muop": pal("f2a03c", "ffbe5e", "d9792c", "5a1e22", stripe="cc5f28", stripe2="b04c22"),
    "ba-tam": pal("f3efe9", "ffffff", "c9c1cd", "6a5570", muzzle="ffffff", muz2="d8d0da", iris="86a862", tailb="dcd6de"),
    "mun": pal("363c5a", "4c5478", "262a42", "14101f", muzzle="424a6b", muz2="2b304a", paw="424a6b", paw2="262a42", tip="4c5478", ear="6a6e98", iris="ffd23c", lid="ffd23c", eye="14101f", nose="7d789c"),
    "tro": pal("98a4ae", "b6c2ca", "727e8c", "3f2a4a", stripe="66707f", stripe2="55606e", muzzle="eef2f3", muz2="bcc6cc", iris="d6c84a"),
    "dai-ca": pal("646273", "7d7b90", "4a4854", "2b1c33", muzzle="f3eee4", muz2="c2bcb4", iris="f5bf3e", lid="2b1c33"),
    "bong": pal("f5f4f3", "ffffff", "c8ccd8", "5f5372", muzzle="ffffff", muz2="d6d8e2", iris="4fa3d8", tail="f4e2bd", tailb="ead2a4", tip="fff6e2"),
    "ca-kho": pal("f0a672", "ffc296", "d08058", "5a2028", stripe="d3764a", muzzle="fff3e2", muz2="e6cdb6", leg="fff3e2", leg2="d6bba6", flank="fff3e2", blaze="fff3e2", iris="e0a030"),
    "muoi": pal("f1d69c", "ffebbd", "d3ad78", "5c2a28", stripe="c5925a", stripe2="ad7a48", muzzle="fff4dc", muz2="e4c898", tip="a86f48", iris="d8902c"),
    "sushi": pal("f7ead8", "fff8ec", "dbc2aa", "3f1d1c", chest="fff8ec", muzzle="6b4334", muz2="55332a", mask="7d5341", paw="55332a", paw2="452822", tip="55332a", leg="7d5341", leg2="6b4334", tail="6b4334", tailb="6b4334",
                 earc="6b4334", ear="c98a86", iris="5fd0f8", nose="2f1614", collar="d8323c", blaze="f7ead8"),
    "boss": pal("343c50", "4a546c", "242a3a", "171222", muzzle="fbfaf6", muz2="c9ccd6", iris="54dc84", lid="171222", blaze="fbfaf6"),
}
RED = {"c": hexc("e23238"), "C": hexc("80182c"), "B": hexc("ffd652")}      # đeo vòng cổ (dắt đi theo xe)


def touch(cid, r, k, c):
    """nét riêng từng con"""
    def at(x, y, ch):
        if c[y][x] != ".":
            c[y][x] = ch
    f = {1: (6, 4 + (1, 0, 0, 1, 0, 0)[k]), 3: (4, 2), 4: (4, 2 + (0, 1, 1, 1, 1, 0)[k])}.get(r)     # góc mặt nhìn thẳng
    if cid == "ba-tam" and f and not (r == 3 and k == 4) and not (r == 4 and 0 < k < 5):              # mắt lim dim
        for ex in (2, 10):
            put(c, "oo\nzz\nii", f[0] + ex, f[1] + 7)
    if cid == "ba-tam" and r == 0:
        put(c, "oo\nzz\nii", 2, 4 + (0, 0, 1, 0, 0, 1)[k] + 7)
    if cid == "dai-ca":
        if f:                                      # tai sứt, sẹo trên mắt
            c[f[1]][f[0] + 11] = "."; c[f[1] + 1][f[0] + 11] = "#"; c[f[1] + 1][f[0] + 12] = "."
            at(f[0] + 9, f[1] + 6, "r"); at(f[0] + 10, f[1] + 5, "r")
        if r == 0:
            b = 4 + (0, 0, 1, 0, 0, 1)[k]
            c[b][9] = "."; c[b + 1][9] = "#"; c[b + 1][8] = "."
            at(4, b + 6, "r"); at(5, b + 5, "r")
    if cid == "bong" and f:                        # má xù
        for dx, dy in ((-1, 9), (-1, 11), (14, 9), (14, 11)):
            if 0 <= f[0] + dx < N and c[f[1] + dy][f[0] + dx] == ".":
                c[f[1] + dy][f[0] + dx] = "#"
        for dx, dy in ((0, 9), (0, 11), (13, 9), (13, 11)):
            at(f[0] + dx, f[1] + dy, "o")
    return c


ROWS = [side, down, up, sit, lick, sleep, eat]


def render(c, p):
    im = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    for y in range(N):
        for x in range(N):
            if c[y][x] != ".":
                im.putpixel((x, y), p[c[y][x]])
    return im


def strip(cid, collar=False):
    p = dict(CATS[cid])
    if collar:
        p.update(RED)
    im = Image.new("RGBA", (N * 42, N), (0, 0, 0, 0))
    for r, f in enumerate(ROWS):
        for k in range(6):
            im.paste(render(touch(cid, r, k, f(k)), p), ((r * 6 + k) * N, 0))
    return im


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    final = "--final" in sys.argv
    dst = FIN if final else OUT
    allc = Image.new("RGBA", (N * 10, N * 10), (150, 146, 140, 255))
    for i, cid in enumerate(CATS):
        a, b = strip(cid), strip(cid, True)
        a.save(dst / f"catw-{cid}.png"); b.save(dst / f"catc-{cid}.png")
        s = a.crop((N * 18, 0, N * 19, N)); s.crop(s.getbbox()).save(dst / f"room2-meo-{cid}.png")
        for j, (im, k) in enumerate(((a, 0), (a, 3), (a, 7), (a, 13), (a, 18), (a, 25), (a, 30), (a, 36), (b, 1), (b, 18))):
            allc.alpha_composite(im.crop((k * N, 0, k * N + N, N)), (j * N, i * N))
    allc.resize((allc.width * 5, allc.height * 5), 0).convert("RGB").save(OUT / "all.png")
    print("xong", "final" if final else "xem truoc")


main()
