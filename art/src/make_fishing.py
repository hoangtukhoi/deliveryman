"""Câu cá bản mới (PLAN_CAU_CA.md): người câu ghép từ thân LimeZu + hình cá cho sổ cá.

Người: thân Postman LimeZu đã đổi màu như shipper (make_shipper_limezu.py), hướng phải (game tự lật):
  - idle-0..5: đứng thở (hàng IDLE), dùng lúc chờ cá
  - cast-0..13: hoạt ảnh "ném" (hàng 12) của LimeZu, dùng lúc quăng cần
  Cần câu KHÔNG vẽ vào ảnh: game vẽ bằng code từ điểm tay (cong được khi cá kéo).
  Điểm tay mỗi khung tự dò: điểm da tay xa nhất về phía trước ở vùng thân; ghi vào fisher.json (toạ độ so với giữa chân).
Cá (TỰ VẼ, style đã chốt với Gemini: bảng màu LimeZu, viền màu viền nhân vật LimeZu 3a3a50, 3 sắc + bụng, sáng từ trên trái):
  6 dáng (thường, tròn, dài, rắn, bẹt, đặc biệt) đổi màu ra 20 loại. Mỗi con 16x12, đầu quay trái.

Ra: art/final/anim/shipper-fish/{idle,cast}-N.png + fisher.json ; art/final/fish/<mã>.png ; art/work/fish_sheet.png (xem thử)
Chạy: python -X utf8 art/src/make_fishing.py
"""
import json
import sys
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
import make_shipper_limezu as S  # noqa: E402  (chạy lại script đó cũng chỉ ghi ra đúng các ảnh cũ)

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/final/anim/shipper-fish"
FISH = ROOT / "art/final/fish"
OUT.mkdir(parents=True, exist_ok=True)
FISH.mkdir(parents=True, exist_ok=True)

THROW = 12
SKIN = {"ffcbb0", "f6a98f", "eaa58a", "ffd9c4", "e59f86", "d78b73"}

# ---------- người câu ----------
idle = [S.recolor(S.raw(S.IDLE, S.R * 6 + i)) for i in range(6)]
cast = [S.recolor(S.raw(THROW, S.R * 14 + i)) for i in range(14)]
skins = set()
for f in idle[:1]:
    px = f.load()
    for y in range(8, 18):
        for x in range(16):
            if px[x, y][3]:
                skins.add("%02x%02x%02x" % px[x, y][:3])


def hand(f):
    """Điểm tay: pixel màu da ở vùng thân (dòng 24..29, dưới cằm) nằm xa nhất về bên phải; không thấy (tay khuất) thì lấy trước bụng."""
    px = f.load()
    best = None
    for y in range(24, 30):
        for x in range(16):
            p = px[x, y]
            if p[3] and "%02x%02x%02x" % p[:3] in (SKIN | skins):
                if best is None or x > best[0] or (x == best[0] and y < best[1]):
                    best = (x, y)
    return best or (12, 26)


allf = idle + cast
boxes = [f.getbbox() for f in allf]
top = min(b[1] for b in boxes)
bot = max(b[3] for b in boxes)
W = 24  # khung rộng cố định, chân ở giữa
meta = {}
names = [f"idle-{i}" for i in range(6)] + [f"cast-{i}" for i in range(14)]
for name, f in zip(names, allf):
    hx, hy = hand(f)
    img = Image.new("RGBA", (W, bot - top))
    img.alpha_composite(f.crop((0, top, 16, bot)), (W // 2 - 8, 0))
    img.save(OUT / f"{name}.png")
    # toạ độ tay so với giữa chân (đáy khung): x sang phải, y âm là lên trên
    meta[name] = [hx - 8, hy - bot]
(OUT / "fisher.json").write_text(json.dumps({"w": W, "h": bot - top, "hand": meta}, indent=1), encoding="utf-8")

# ---------- cá ----------
H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
OUTL = H("3a3a50")
WHITE, PUPIL = H("f4f4f4"), H("24242c")

#FISHPART
# Bản 2 (chốt với Gemini 2026-12-19): 24x14, mỗi loài khác hẳn bóng dáng (lưng, đuôi, đầu, râu) rồi mới tới hoa văn.
# Mỗi loài: B thân, F vây (dạng "y:x0-x1,x2 y:..."), eye (x,y) = con ngươi ở x, tròng trắng x+1 (nhìn về trước),
# mouth/k, r râu, c điểm màu nhấn, e điểm trắng thêm. Thân tự đổ bóng: lưng tối, giữa, bụng sáng, 1 vệt sáng ngắn trên lưng.
# Viền 3a3a50 tự thêm quanh thân + vây. Đầu quay trái; đuối, rùa, cua nhìn từ trên.
FW, FH = 24, 14
D = {
"ca-ro": dict(B="3:5-15 4:3-17 5:2-18 6:1-18 7:1-18 8:1-18 9:2-18 10:3-16 11:5-14",
              F="1:7,9,11,13,15 2:6-16 3:16 4:20-21 5:19-22 6:19-22 7:19-22 8:19-22 9:20-21 11:15 12:8-9,14", eye=(3, 6), k="7:1"),
"ca-tra": dict(B="4:5-14 5:3-16 6:2-18 7:1-19 8:2-18 9:4-14",
               F="1:9 2:8-9 3:7-10 3:22 4:21-22 5:20-21 6:20 8:20 9:20-21 10:21-22 11:22 10:7-8,12-13", eye=(3, 6), k="8:2", r="9:1 10:0"),
"ca-tre": dict(B="5:3-19 6:1-20 7:1-20 8:2-19 9:4-18",
               F="4:7-19 10:9-19 5:21 6:21-22 7:21-22 8:21-22 9:20-21", eye=(3, 6), k="7:1", r="8:0 9:0 10:0 9:1 10:1 11:2 12:2"),
"ca-loc": dict(B="4:4-17 5:2-18 6:1-18 7:1-18 8:2-18 9:4-17",
               F="3:7-17 10:10-17 4:20 5:19-21 6:19-22 7:19-22 8:19-21 9:20", eye=(3, 5), k="7:1"),
"tom-cang": dict(B="4:4-9 5:3-11 6:3-13 7:5-16 8:8-18 9:13-19",
                 F="10:5,7,9,11 9:20-21 10:19-22 11:19-22 8:19", eye=(4, 4), r="1:0-6 2:6-7 3:7",
                 c="4:1-3 6:0-2 7:0-1 8:1-2 7:2 6:3"),
"ca-bong": dict(B="3:3-12 4:2-16 5:1-17 6:1-18 7:1-18 8:1-17 9:2-16 10:4-13",
                F="1:6-8 2:5-9 2:13-15 3:13-17 5:20-21 6:19-22 7:19-22 8:18-21 9:17-20 11:10-13", eye=(4, 3), k="7:1-3"),
"luon": dict(B="2:18-21 3:16-22 4:14-18,21-22 5:12-16 6:1-5,10-14 7:1-13 8:2-11 9:5-8", eye=(2, 6), k="7:1"),
"chep-vang": dict(B="3:6-14 4:4-16 5:2-17 6:1-18 7:1-18 8:2-17 9:3-16 10:5-13",
                  F="1:8-12 2:7-15 3:15-16 3:21-22 4:20-22 5:19-21 6:19-20 7:19-20 8:19-21 9:20-22 10:21-22 11:7-8,12-13",
                  eye=(3, 6), k="7:1", r="8:0 9:1"),
"ca-nuc": dict(B="5:5-13 6:3-16 7:2-18 8:3-16 9:5-12",
               F="3:8-9 4:7-10 3:22 4:21-22 5:20-21 6:19-20 8:19-20 9:20-21 10:21-22 11:22 7:19 10:9-10", eye=(4, 6), k="7:2"),
"ca-hong": dict(B="3:6-13 4:4-15 5:3-16 6:2-18 7:1-18 8:2-18 9:3-16 10:5-14 11:8-12",
                F="1:6,8,10,12,14 2:5-15 3:14-16 4:21-22 5:20-22 6:19-21 7:19-20 8:19-21 9:20-22 10:21-22 12:10-12",
                eye=(4, 5), e="4:4 5:4", k="7:1"),
"cua-bien": dict(B="4:7-16 5:5-18 6:4-19 7:4-19 8:5-18 9:7-16",
                 F="7:2-3 8:1-2 9:2-3 10:1-2 11:3 7:20-21 8:21-22 9:20-21 10:21-22 11:20",
                 c="1:1-3 2:0-3 3:1-2 4:3-4 5:4 1:20-22 2:20-23 3:21-22 4:19-20 5:19", k="3:9,14 4:9,14"),
"muc": dict(B="5:9-19 6:6-21 7:6-21 8:9-19 5:5-8 6:4-8 7:4-8 8:5-8",
            F="3:20-21 4:19-22 9:19-22 10:20-21", eye=(5, 6),
            c="5:3 6:1-3 7:2-3 8:1-3 9:2 4:2 5:0 7:0 9:0 10:1"),
"ca-mu": dict(B="3:6-15 4:3-17 5:2-18 6:1-18 7:1-18 8:1-18 9:2-17 10:4-15",
              F="1:6,8,10,12 2:5-14 3:16-17 4:20 5:19-21 6:19-22 7:19-22 8:19-22 9:19-21 10:20 11:11-13", eye=(4, 5), k="7:1-3 8:1"),
"ca-duoi": dict(B="0:7 1:6-8 2:5-9 3:4-10 4:3-11 5:2-12 6:1-14 7:1-14 8:2-12 9:3-11 10:4-10 11:5-9 12:6-8 13:7",
                eye=(5, 5), e="6:8", k="8:5", r="7:15-17 6:18-19 7:20-21 8:22-23"),
"rua-bien": dict(B="3:7-15 4:6-16 5:5-17 6:5-17 7:5-17 8:5-17 9:6-16 10:7-15 5:1-4 6:1-4 7:1-4 8:2-3",
                 F="1:6-8 2:5-8 3:5-6 12:6-8 11:5-8 10:5-6 2:15-16 3:16-17 11:15-16 10:16-17 6:18 7:18", k="5:2 7:2"),
"ca-diec": dict(B="4:8-14 5:6-16 6:5-17 7:5-17 8:6-16 9:8-14",
                F="2:10-12 3:9-14 4:20-21 5:19-21 6:18-20 7:18-20 8:19-21 9:20-21 10:10-11", eye=(7, 6), k="7:5"),
"ca-me": dict(B="3:7-15 4:4-17 5:2-18 6:1-18 7:1-18 8:1-18 9:2-17 10:4-14",
              F="1:10-11 2:9-12 3:22 4:21-22 5:20-21 6:19-20 7:19-20 8:19-20 9:20-21 10:21-22 11:22 11:11-12",
              eye=(3, 8), k="5:1-2"),
"ca-lang": dict(B="4:4-16 5:2-18 6:1-19 7:1-19 8:2-17 9:4-15",
                F="2:7-8 3:6-9 3:13-15 3:22 4:21-22 5:20-21 6:20 7:20 8:20-21 9:21-22 10:22 10:10-13", eye=(3, 6), k="7:1",
                r="6:0 5:0 4:1 3:2 2:3 8:0 9:0 10:1 11:1 12:2"),
"ca-tram": dict(B="4:5-16 5:3-17 6:2-18 7:1-18 8:2-18 9:3-17 10:6-15",
                F="2:9-11 3:8-12 4:21-22 5:20-22 6:19-21 7:19-21 8:19-21 9:20-22 10:21-22 11:8-9,13-14", eye=(3, 6), k="7:1"),
"chep-rau": dict(B="2:7-13 3:5-15 4:3-16 5:2-17 6:1-17 7:1-17 8:2-16 9:3-15 10:5-13",
                 F="0:8-12 1:7-14 2:14-15 2:20-23 3:19-23 4:18-22 5:18-21 6:18-20 7:18-20 8:18-21 9:18-22 10:19-23 11:20-23 12:22-23 11:6-8,12-14 12:6-7",
                 eye=(3, 5), k="7:1", r="8:0 9:0 10:1 11:1 12:0"),
}


def pts(spec):
    out = []
    for part in (spec or "").split():
        y, xs = part.split(":")
        for seg in xs.split(","):
            a, _, b = seg.partition("-")
            out += [(x, int(y)) for x in range(int(a), int(b or a) + 1)]
    return out


def masks(fid):
    d = D[fid]
    m = [["."] * FW for _ in range(FH)]
    put = lambda spec, ch: [m[y].__setitem__(x, ch) for x, y in pts(spec) if 0 <= x < FW and 0 <= y < FH]
    put(d.get("F"), "f"); put(d.get("B"), "#"); put(d.get("c"), "c"); put(d.get("r"), "r")
    if "eye" in d:
        x, y = d["eye"]; m[y][x] = "k"; m[y][x + 1] = "e"
    put(d.get("e"), "e"); put(d.get("k"), "k")
    return m


# màu: lưng tối, giữa, sáng, bụng, vây, nhấn
C = {
"ca-ro": ("3f5a36", "5f7d45", "8eac5e", "d9cc8c", "4d6a3c", "34452c"),
"ca-tra": ("3e4e66", "62748c", "9db0c4", "e8edf1", "56657a", "2c3648"),
"ca-tre": ("262a3c", "3b4058", "5c6280", "8a8ea6", "2e3248", "1c1e2c"),
"ca-loc": ("2f3a26", "4c5a38", "778a54", "c9c39a", "3e4a30", "1f261a"),
"tom-cang": ("3a5a9a", "5c86c8", "a4c4ec", "d8e6f6", "6e90c8", "2a4ec4"),
"ca-bong": ("5e4630", "86663f", "b89566", "e6d2a6", "6c5236", "3c2c1e"),
"luon": ("5c4a1c", "8c7230", "c0a456", "e8d890", "6c5824", "3e3212"),
"chep-vang": ("b07a14", "eeb52c", "ffe07a", "fff2c4", "e0a030", "fff8e0"),
"ca-nuc": ("234a74", "3e78a8", "86bad8", "e8f2f6", "3a6890", "16304c"),
"ca-hong": ("9a2c38", "d44a4a", "f48a7a", "ffd8c8", "c03c44", "fff0e8"),
"cua-bien": ("6a3420", "a8523a", "d8865a", "eac8a0", "8a4630", "b84a2c"),
"muc": ("b07c6c", "e2b4a2", "f6dccf", "fff4ee", "c8968a", "a06a5c"),
"ca-mu": ("5a3a2c", "8a5a40", "b8845c", "e8c8a4", "6e4a34", "e0603c"),
"ca-duoi": ("3a4458", "5a6a80", "8a9cb0", "c8d2dc", "4a566a", "2c3444"),
"rua-bien": ("2a5a36", "3e7e44", "78b060", "d8e6a8", "6a9a58", "c8b070"),
"ca-diec": ("666a78", "9aa0ae", "cfd4dc", "f0f2f4", "848a98", "50545e"),
"ca-me": ("56687a", "8a9cae", "c0ccd8", "eef2f4", "74869a", "40505e"),
"ca-lang": ("6a4a5e", "94748a", "c4a6b6", "eedce6", "7e6274", "4a3442"),
"ca-tram": ("364628", "566c38", "8a9e5a", "dcdca8", "4a5c30", "26321a"),
"chep-rau": ("b8401c", "e8662c", "ffa060", "fff0d8", "f08848", "f6f2ea"),
}
FISHES = list(D.keys())


def pattern(fid, x, y, rel, top, bot):
    """hoa văn riêng từng loài trên ô thân; trả màu-chữ hoặc None"""
    if fid == "ca-ro" and x in (8, 12, 16) and .2 < rel < .8: return "d"
    if fid == "ca-tra" and abs(rel - .5) < .09 and x > 4: return "l"                    # đường bên sáng
    if fid == "ca-loc" and .15 < rel < .75 and (x // 3 + int(rel * 4)) % 3 == 0 and x > 4: return "c"  # vằn đốm
    if fid == "ca-bong" and (x * 7 + y * 5) % 9 == 0 and x > 3: return "c"                  # lốm đốm
    if fid == "luon" and rel < .3: return "d"
    if fid in ("chep-vang", "ca-diec", "ca-tram") and .15 < rel < .8 and x > 4:          # vảy hình lưới
        if (x + (y % 2) * 2) % 4 == 0: return "l" if fid == "chep-vang" else "d"
    if fid == "chep-vang" and (x, y) in ((9, 5), (14, 7), (18, 6)): return "c"           # lấp lánh
    if fid == "ca-nuc" and rel < .45 and (x + y * 2) % 5 == 0: return "c"                 # vệt sóng lưng
    if fid == "ca-mu" and (x * 3 + y * 7) % 8 == 0 and x > 3: return "c"                  # chấm cam
    if fid == "ca-me" and rel < .5 and x < 7: return "m"
    if fid == "ca-duoi" and (x * 5 + y * 3) % 11 == 0: return "l"
    if fid == "rua-bien" and ((x - 4) % 4 == 0 or (y - 4) % 3 == 0) and 5 <= y <= 9: return "c"   # vân mai
    if fid == "chep-rau":                                                                  # koi: mảng trắng đỏ
        if (x < 7 and rel < .45) or (10 <= x <= 14 and rel > .3) or (18 <= x <= 20 and rel < .6): return "c"
    if fid == "cua-bien" and (x + y) % 5 == 0: return "l"
    if fid == "muc" and (x * 3 + y) % 7 == 0: return "c"
    return None


def draw(fid):
    m = masks(fid)
    d, md, l, b, f, c = (H(v) for v in C[fid])
    pal = {"d": d, "m": md, "l": l, "b": b, "f": f, "c": H(C[fid][5]), "e": WHITE, "k": PUPIL, "o": OUTL, "w": WHITE, "r": H("5a5a70")}
    img = Image.new("RGBA", (FW, FH))
    px = img.load()
    solid = lambda x, y: 0 <= x < FW and 0 <= y < FH and m[y][x] not in ".r"
    for x in range(FW):
        col = [y for y in range(FH) if m[y][x] in "#ek"]
        if not col: continue
        top, bot = min(col), max(col)
        for y in range(FH):
            ch = m[y][x]
            if ch == "#":
                rel = (y - top) / max(1, bot - top)
                p = pattern(fid, x, y, rel, top, bot)
                if p: px[x, y] = pal[p]; continue
                if y == top + 1 and 4 < x < 11 and fid not in ("ca-duoi", "rua-bien", "cua-bien"): px[x, y] = l          # vệt sáng trên lưng
                elif rel < .38: px[x, y] = d
                elif rel > .7: px[x, y] = b
                else: px[x, y] = md
    for y in range(FH):
        for x in range(FW):
            ch = m[y][x]
            if ch == "f": px[x, y] = f if (x + y) % 3 else d             # vây có tia
            elif ch in "ekowcr" and ch != "#": px[x, y] = pal[ch]
    for y in range(FH):                                                    # viền ngoài
        for x in range(FW):
            if m[y][x] in ".r" and any(solid(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                if px[x, y][3] == 0 or m[y][x] == ".": px[x, y] = OUTL
    return img


sheet = Image.new("RGBA", (5 * 28, 4 * 18), (120, 170, 200, 255))
for i, fid in enumerate(FISHES):
    im = draw(fid)
    im.save(FISH / f"{fid}.png")
    sheet.alpha_composite(im, ((i % 5) * 28 + 2, (i // 5) * 18 + 2))
sheet.resize((sheet.width * 5, sheet.height * 5), Image.NEAREST).save(ROOT / "art/work/fish_sheet.png")
print("ok", len(FISHES), "cá;", json.dumps(meta))
