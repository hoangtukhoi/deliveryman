"""Hướng đi XUỐNG (mặt trước) và NGANG (nhìn nghiêng, đi sang phải) cho 4 người đi bộ.

Vì sao: ảnh người đi bộ vẽ đứng nhìn sau lưng (đi lên). Engine xoay 90 độ thì người nằm ra đất,
nên mỗi hướng cần bộ ảnh riêng. Đi sang trái thì engine lật gương bộ side.

- down: lấy từng frame đi lên đã duyệt, vẽ lại phần đầu thành mặt (da, 2 mắt), giữ nguyên thân và chân.
- side: vẽ tay theo bản đồ ký tự (tham chiếu: art/raw/people/ped-vendor-walk-side.png của Gemini,
  dáng gánh hàng đi sang phải). Thân chung một khuôn, đổi đầu/màu áo/quần theo từng người.

Ra: art/final/anim/ped-<kiểu>-walk-down/ và -walk-side/ (f0..f3, sheet.png, sheet.json, preview.gif).
Chạy: python art/src/make_ped_dirs.py
"""
import json
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
FINAL = ROOT / "art/final/anim"
PAL = {}


def _walk(d):
    for k, v in d.items():
        if isinstance(v, str) and v.startswith("#"):
            PAL[k] = tuple(int(v[i:i + 2], 16) for i in (1, 3, 5)) + (255,)
        elif isinstance(v, dict):
            _walk(v)


_walk(json.loads((ROOT / "art/palette.json").read_text(encoding="utf8")))

# ký tự -> tên màu trong palette (giống lưới in ra khi phân tích ảnh đã duyệt)
CODE = {"#": "outline", "s": "skin", "S": "skin-light", "d": "skin-dark", "m": "skin-mid", "Y": "wall-yellow-light",
        "y": "wall-yellow-dark", "D": "asphalt-deep", "a": "asphalt", "A": "asphalt-light", "W": "white", "w": "paint-line",
        "L": "metal-light", "M": "metal", "c": "concrete", "B": "blue-deep", "b": "blue-dark", "p": "purple-dark",
        "r": "brick-light", "R": "brick", "x": "red-dark", "h": "hair"}
INV = {}
for k, v in CODE.items():
    INV.setdefault(PAL[v], k)

PEOPLE = {"nonla": (11, 21), "man": (10, 22), "girl": (11, 20), "vendor": (24, 22)}


def to_rows(im):
    return [["." if im.getpixel((x, y))[3] == 0 else INV.get(im.getpixel((x, y)), "?") for x in range(im.width)]
            for y in range(im.height)]


def to_img(rows):
    h, w = len(rows), max(len(r) for r in rows)
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if c != ".":
                im.putpixel((x, y), PAL[CODE[c]])
    return im


# ---------- hướng xuống: sửa đầu thành mặt ----------
# (hàng, chuỗi thay thế đúng bề rộng frame). Mắt = pixel viền trên nền da.
FACE = {
    "nonla": {7: "..#s#s#s#.."},
    "man": {3: "..#DsssD#.", 4: "..#s#s#s#.", 5: "...#sss#..", 6: "...#ss#..."},
    "girl": {3: "..#DsssD#..", 4: "..#s#s#s#..", 5: "..#D#s#D#..", 6: "...#sss#..."},
    "vendor": {7: "........#s#sss#s#......."},
}


def make_down(kind):
    w, h = PEOPLE[kind]
    sheet = Image.open(FINAL / f"ped-{kind}-walk/sheet.png").convert("RGBA")
    frames = []
    for i in range(4):
        rows = to_rows(sheet.crop((i * w, 0, i * w + w, h)))
        for r, s in FACE[kind].items():
            assert len(s) == w, (kind, r, len(s), w)
            for x, c in enumerate(s):
                if c != "." or rows[r][x] != ".":
                    rows[r][x] = c if c != "." else rows[r][x]
        frames.append(to_img(rows))
    return frames


# ---------- hướng ngang: khuôn thân chung, mặt quay sang phải ----------
# Thân 10 cột. Ký hiệu khuôn: T/t = áo sáng/tối, P/p = quần chân trước/chân sau, K = giày, H/G = tóc/mũ,
# F = da mặt/tay. Mỗi người thay các ký hiệu này bằng màu riêng.
HEAD = {
    "hair": ["...####...",
             "..#GGGG#..",
             ".#GGGGGG#.",
             ".#GGGFFF#.",
             ".#GGF#FF#.",
             "..#GFFF#..",
             "...#FF#..."],
    "girl": ["...####...",
             "..#GGGG#..",
             ".#GGGGGG#.",
             "#GGGGFFF#.",
             "#G#GF#FF#.",
             "#G##FFF#..",
             ".#..#FF#..."[:10]],
    "nonla": ["....##....",
              "...#HH#...",
              "..#HHGH#..",
              ".#HGHHHH#.",
              "#GGGGGGGG#",
              "..#FF#F#..",
              "...#FF#..."],
}
TORSO = ["..#TTTT#..",
         ".#TTTTTT#.",
         ".#tTTTTT#.",
         ".#tTTTTT#.",
         ".#tTTTTT#.",
         "..#tTTT#..",
         "..#PPPP#.."]
# tay: (frame) -> các pixel (hàng trong thân, cột, ký hiệu) đè lên thân
ARMS = {
    0: [(2, 6, "U"), (3, 7, "U"), (4, 8, "F"), (4, 9, "#")],    # tay vung ra trước
    1: [(2, 5, "u"), (3, 5, "u"), (4, 5, "u"), (5, 5, "F")],    # tay buông
    2: [(2, 3, "u"), (3, 2, "u"), (4, 1, "F"), (4, 0, "#")],    # tay vung ra sau
    3: [(2, 5, "u"), (3, 5, "u"), (4, 5, "u"), (5, 5, "F")],
}
LEGS = {
    0: ["..#PPPPP#.",
        ".#pp##PP#.",
        ".#p#..#P#.",
        "#p#...#P#.",
        "#p#....#P#",
        "#KK#...#KK#"[:10],
        "###....###"],
    1: ["..#pPPP#..",
        "...#pP#...",
        "...#pP#...",
        "...#pP#...",
        "...#pP#...",
        "...#KKK#..",
        "...#####.."],
}
LEGS[2] = [r.replace("p", "x").replace("P", "p").replace("x", "P") for r in LEGS[0]]
LEGS[3] = LEGS[1]

LOOK = {
    "man": dict(head="hair", G="D", F="s", T="W", t="L", P="B", p="b", K="#"),
    "girl": dict(head="girl", G="D", F="s", T="b", t="B", U="W", u="L", top=2, P="D", p="a", K="x"),  # áo trắng, yếm xanh
    "nonla": dict(head="nonla", G="y", H="Y", F="s", T="m", t="d", P="D", p="a", K="#"),
    "vendor": dict(head="nonla", G="y", H="Y", F="s", T="c", t="A", P="D", p="a", K="#"),
}


def side_frame(kind, f):
    lk = LOOK[kind]
    rows = [list(r) for r in HEAD[lk["head"]]] + [list(r) for r in TORSO[:6]] + [list(r) for r in LEGS[f]]
    top = len(HEAD[lk["head"]])
    for r in range(lk.get("top", 0)):                          # vai áo khác màu thân (áo trắng dưới yếm)
        rows[top + r] = ["U" if c == "T" else "u" if c == "t" else c for c in rows[top + r]]
    for (r, c, s) in ARMS[f]:
        rows[top + r][c] = s
    out = []
    for r in rows:
        sleeve = {"U": lk.get("U", lk["T"]), "u": lk.get("u", lk["t"])}
        out.append([sleeve[c] if c in sleeve else lk.get(c, c) if c in "GHFTtPpK" else c for c in r])
    return out


def add_pole(rows, f):
    """Gánh: đòn tre mảnh (1 hàng viền, như bản đi lên) ngang vai, 2 thúng nhỏ treo 2 đầu. Rộng 24.
    Thúng nảy 1 px ở frame bước, giống sheet đi lên."""
    W, off, py = 24, 7, 8
    grid = [["."] * W for _ in range(len(rows) + 1)]
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if c != ".":
                grid[y][x + off] = c
    for x in range(1, W - 1):
        if not (off + 2 <= x <= off + 7) or grid[py][x] in "T":
            grid[py][x] = "#"
    grid[py][1] = grid[py][W - 2] = "y"                          # 2 đầu đòn
    bob = 1 if f in (0, 2) else 0
    basket = [".#..#.",
              ".#..#.",
              "#RyyR#",
              "#ydyd#",
              ".####."]
    for bx in (0, W - 6):
        for j, r in enumerate(basket):
            for i, c in enumerate(r):
                if c != ".":
                    grid[py + 1 + j + bob][bx + i] = c
    return grid


def make_side(kind):
    frames = []
    for f in range(4):
        rows = side_frame(kind, f)
        if kind == "vendor":
            rows = add_pole(rows, f)
        frames.append(to_img(rows))
    return frames


# ---------- nữ sinh: vẽ tay theo mẫu Gemini (raw/people/ped-girl-walk-down.png, -side.png) ----------
# Tóc đuôi ngựa đen, sơ mi trắng, cặp xanh đeo sau lưng, váy đen, tất trắng, giày đỏ.
GIRL_DOWN_TOP = ["...#####...",
                 "..#DDDDD#..",
                 ".#DDaDDDD#.",
                 ".#DDDDDDD#.",
                 ".#DsssssD#.",
                 ".#Ds#s#sD#.",
                 "..#DsssD#..",
                 "..#bWsWb#..",
                 ".#WbWWWbW#.",
                 ".#WbWLWbW#.",
                 ".#sbLLLbs#.",
                 ".#s#DDD#s#.",
                 "#S#DDDDD#S#",
                 ".#DDDDDDD#.",
                 "..#DaDaD#.."]
GIRL_DOWN_LEGS = {
    0: ["...#s#s#...", "...#s#W#...", "...#W#x#...", "...#x###...", "...###....."],
    1: ["...#s#s#...", "...#s#s#...", "...#W#W#...", "...#x#x#...", "...#####..."],
    2: ["...#s#s#...", "...#W#s#...", "...#x#W#...", "...###x#...", ".....###..."],
}
GIRL_DOWN_LEGS[3] = GIRL_DOWN_LEGS[1]
GIRL_SIDE_TOP = ["....####...",
                 "...#DDDD#..",
                 ".##DDDDDD#.",
                 "#DD#DDDsD#.",
                 "#D##DDs#s#.",
                 ".#.#DDsss#.",
                 "....#Dss#..",
                 "..##bWWW#..",
                 ".#bbbWWWW#.",
                 ".#bbbWW{W#.",
                 ".#bBbWW{W#.",
                 "..#bbW#}#..",
                 "...#DDDD#..",
                 "..#DDDDDD#.",
                 "...#DaDD#.."]
# { = tay (da), } = bàn tay; khung bước thì tay vung
GIRL_SIDE_LEGS = {
    0: ["..#s#..#s#.", "..#s#..#s#.", ".#W#....#W#", ".#x#....#x#", ".###....###"],
    1: ["....#s#....", "....#s#....", "....#W#....", "....#xx#...", "....####..."],
}
GIRL_SIDE_LEGS[2] = GIRL_SIDE_LEGS[0]
GIRL_SIDE_LEGS[3] = GIRL_SIDE_LEGS[1]
GIRL_SIDE_ARM = {0: ("s", "s"), 1: ("s", "s"), 2: ("W", "W"), 3: ("s", "s")}


def girl_frames(view):
    out = []
    for f in range(4):
        if view == "down":
            rows = GIRL_DOWN_TOP + GIRL_DOWN_LEGS[f]
        else:
            arm = GIRL_SIDE_ARM[f]
            top = [r.replace("{", arm[0]).replace("}", "s") for r in GIRL_SIDE_TOP]
            if f == 0:                                         # tay vung ra trước
                top[11] = "..#bbW#Ws#."
            elif f == 2:                                       # tay vung ra sau (che sau cặp)
                top[11] = ".#s#bWW#...".ljust(11, ".")[:11]
            rows = top + GIRL_SIDE_LEGS[f]
        for r in rows:
            assert len(r) == 11, (view, f, r)
        out.append(to_img([list(r) for r in rows]))
    return out


def save(kind, suffix, frames, doc):
    w = max(f.width for f in frames)
    h = max(f.height for f in frames)
    out = FINAL / f"ped-{kind}-walk-{suffix}"
    out.mkdir(parents=True, exist_ok=True)
    sheet = Image.new("RGBA", (w * 4, h), (0, 0, 0, 0))
    gif = []
    for i, f in enumerate(frames):
        c = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        c.alpha_composite(f, ((w - f.width) // 2, h - f.height))
        c.save(out / f"f{i}.png")
        sheet.alpha_composite(c, (i * w, 0))
        bg = Image.new("RGBA", (w, h), PAL["concrete-light"] if "concrete-light" in PAL else (160, 160, 168, 255))
        bg.alpha_composite(c)
        gif.append(bg.resize((w * 8, h * 8), Image.NEAREST).convert("P"))
    sheet.save(out / "sheet.png")
    gif[0].save(out / "preview.gif", save_all=True, append_images=gif[1:], duration=166, loop=0)
    (out / "sheet.json").write_text(json.dumps({
        "frames": 4, "frame_size": [w, h], "fps": 6, "loop": True, "anchor": [w // 2, h - 2], "_doc": doc,
    }, ensure_ascii=False, indent=2), encoding="utf8")
    return sheet


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    sheets = []
    for kind in PEOPLE:
        d = save(kind, "down", girl_frames("down") if kind == "girl" else make_down(kind),
                 "Đi XUỐNG (thấy mặt). Lấy từ sheet đi lên đã duyệt, vẽ lại đầu thành mặt (src/make_ped_dirs.py).")
        s = save(kind, "side", girl_frames("side") if kind == "girl" else make_side(kind),
                 "Đi sang PHẢI, nhìn nghiêng; đi sang trái engine lật gương. Vẽ bằng code (src/make_ped_dirs.py).")
        sheets += [d, s]
    bad = 0
    pal = set(PAL.values())
    for s in sheets:
        for p in s.getdata():
            if p[3] not in (0, 255) or (p[3] == 255 and p not in pal):
                bad += 1
    print("xong, pixel sai palette:", bad)


if __name__ == "__main__":
    main()
