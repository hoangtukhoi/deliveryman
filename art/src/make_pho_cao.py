"""Bản 2.1.1: phố ngó từ cửa kính tầng 25 nhà chị Mai (Nha.cs, NhaMai). Không vẽ tay: lấy hình toàn cảnh khu Hẻm Rối do chính game vẽ ra (toàn hình LimeZu),
thu nhỏ theo phối cảnh: hàng càng xa càng thu nhiều, nối hai mép bản đồ lại với nhau thì ra khúc sông có cầu bắc qua.
Đầu vào (chụp bằng art/work/v21/sh.sh): toancanh2-n60, n220, n380, n540, n700 (ban ngày, năm lúc khác nhau để xoá xe cộ đang chạy), toancanh2-dem (20h30, lấy cửa sổ sáng đèn), art/final/map21/hem_roi.json (chỗ cột đèn)
Đầu ra: art/final/props/nha/pho-<to|nho>.png (trên: ban ngày, dưới: ban đêm; trời để trong), pho.json (tỉ lệ từng hàng, các con đường, để game cho xe chạy)
Chạy: python -X utf8 art/src/make_pho_cao.py  rồi  python -X utf8 art/work/v21/sync.py"""
import json
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
D = ROOT / "art/work/v21/shots"
OUT = ROOT / "art/final/props/nha"
LUU = ROOT / "art/work/v22/pho"


def nen():
    """bản đồ không có xe: trung vị của năm tấm; tấm đêm chỉ lấy mấy ô cửa sáng đèn"""
    f = LUU / "nen.npz"
    if f.exists():
        z = np.load(f); return z["a"], z["b"]
    L = np.stack([np.asarray(Image.open(D / f"toancanh2-n{k}.png").convert("RGB")) for k in (60, 220, 380, 540, 700)]); a = np.median(L, axis=0).astype(np.uint8)
    n = np.asarray(Image.open(D / "toancanh2-dem.png").convert("RGB")).astype(int); d = n - a.astype(int)
    sang = (n[..., 0] > 190) & (n[..., 1] > 140) & (n[..., 2] < 190) & (d[..., 0] > 40)      # vàng ấm, sáng hơn ban ngày hẳn
    LUU.mkdir(exist_ok=True); np.savez_compressed(f, a=a, b=sang); return a, sang




def tich(a):
    c = np.zeros((a.shape[0] + 1, a.shape[1] + 1) + a.shape[2:], np.float64); c[1:, 1:] = a.astype(np.float64).cumsum(0).cumsum(1); return c


BLK, X0, X1, GI = 352, 176, 2292, 2292 - 176                            # nhịp ô phố; khúc giữa bản đồ (từ mép ô phố đầu tới hết con đường bên phải)
MAU_NUOC, NOI = (60, 163, 180), 150                     # nước nới thêm cho ra khúc sông


def the_gioi():
    """nối ngang: phố | sông | phố | phố lật ngược. Trả về (ban ngày, cửa sáng đèn, cột đèn, tim các con đường dọc, chỗ sông)"""
    a, s = nen(); J = json.loads((ROOT / "art/final/map21/hem_roi.json").read_text(encoding="utf-8")); H, W = s.shape
    ok = np.zeros_like(s)
    for c in J["cua"]:                                   # chỉ nhận vệt sáng nằm quanh ô cửa, bỏ đèn xe
        x, y = int(c[1]), int(c[2]); ok[max(0, y - 22):y + 14, max(0, x - 16):x + 17] = True
    s = s & ok; den = np.zeros_like(s)
    for x, y, r, t in J["den"]:
        if r < 40 and 0 <= y < H and 0 <= x < W:
            den[max(0, int(y) - 3):int(y) + 4, max(0, int(x) - 3):int(x) + 4] = True
    song = lambda m, fill: np.concatenate([m[:, X1:2352], np.repeat(fill[:, None], NOI, 1), m[:, 50:X0]], 1)   # bờ phải + nước nới rộng + bờ trái có con đường
    nhua = (np.ptp(a[:, 2:12].astype(int), axis=2) < 14).all(1) & (a[:, 2:12].mean((1, 2)) < 110); cot = np.tile(np.array(MAU_NUOC, np.uint8), (H, 1)); y = 0   # hàng mặt đường nhựa: có cầu bắc qua
    for i in range(H - 10):                              # vạch kẻ trắng giữa đường không làm đứt cầu
        if nhua[i] and not nhua[i + 1] and nhua[i + 2:i + 10].any():
            nhua[i + 1] = True
    while y < H:
        z = y
        while z < H and nhua[z]:
            z += 1
        if z - y >= 40:
            cot[max(0, y - 5):min(H, z + 5)] = np.array((84, 80, 84)); cot[max(0, y - 5):y] = cot[z:min(H, z + 5)] = np.array((196, 192, 204)); cot[z + 5:min(H, z + 14)] = np.array((40, 104, 138))   # mặt cầu, lan can, bóng cầu dưới nước
        y = z + 1
    rong = 2352 - X1 + NOI + X0 - 50; giua = X1 - X0
    noi = lambda m, f: np.concatenate([m[:, X0:X1], m[:, X0:X1], song(m, f), m[:, X0:X1], m[:, X0:X1 - 66][:, ::-1], m[:, X1 - 66:X1], m[:, X0:X1]], 1)
    k0 = np.zeros(H, bool); doc = []; o = 0
    for w, lat in ((giua, 0), (giua, 0), (rong, 2), (giua, 0), (giua - 66, 1), (66, 3), (giua, 0)):
        if lat == 0:
            doc += [o + x - X0 for x in range(110 + 33 + BLK, X1, BLK)]
        elif lat == 1:
            doc += [o + (X1 - 66 - x) for x in range(110 + 33 + BLK, X1 - 66, BLK)]
        elif lat == 2:
            doc += [o + 2352 - X1 + NOI + 110 + 33 - 50]
        else:
            doc += [o + 33]
        o += w
    return noi(a, cot), noi(s, k0), noi(den, k0), sorted(doc), 2 * giua + 2352 - X1 + NOI // 2


def ve(W, H, hz, s1, d0, yn, xc, G):
    """W x H điểm, đường chân trời ở hàng hz. Hàng cách chân trời d điểm: một điểm ảnh bằng s = s1 * (D + d0) / (d + d0) điểm bản đồ"""
    a, sang, den, doc, _ = G; D = H - hz; C, S, L = tich(a), tich(sang[..., None]), tich(den[..., None]); hh, ww = sang.shape; ng = np.zeros((H, W, 4), np.uint8); dm = ng.copy(); y = float(yn)
    for r in range(H - 1, hz - 1, -1):
        s = s1 * (D + d0) / (r - hz + d0); y0, y1 = max(0, int(round(y - s))), max(1, int(round(y))); y -= s
        for c in range(W):
            x0 = int(round(xc + (c - W / 2) * s)); x1 = max(x0 + 1, int(round(xc + (c + 1 - W / 2) * s))); lx = -(x0 // GI) * GI if x0 < 0 else 0; x0, x1 = min(ww - 1, x0 + lx), min(ww, x1 + lx); n = (x1 - x0) * (y1 - y0)
            if n <= 0:
                raise SystemExit(f"het ban do o hang {r}")
            lay = lambda T: (T[y1, x1] - T[y0, x1] - T[y1, x0] + T[y0, x0]) / n
            m = lay(C); k, l = float(lay(S)[0]), float(lay(L)[0]); ng[r, c] = (*np.clip(m, 0, 255), 255)
            e = m * np.array((.30, .36, .58)) + np.array((6, 8, 22)); e = e * (1 - min(1, k * 2.2)) + np.array((255, 214, 120)) * min(1, k * 2.2); e = e + np.array((255, 205, 120)) * min(.95, l * 3.2)
            dm[r, c] = (*np.clip(e, 0, 255), 255)
    return ng, dm


def nha_xa(ng, dm, hz, cao, seed=7):
    """mấy toà nhà cao phía chân trời: nhà LimeZu thu nhỏ"""
    import map21, random
    rd = random.Random(seed); T = [Image.open(p).convert("RGBA") for p in sorted((map21.TS / "4_Generic_Building_Singles_16x16").glob("*.png")) if p.stem.split("16x16_")[1] in ("Condo_3_46", "Condo_4_40", "Condo_5_1", "Condo_6_Example", "Condo_8", "Condo_9_Example", "Condo_Example")]
    W = ng.shape[1]; x = -4
    while x < W:
        t = T[rd.randrange(len(T))]; t = t.crop(t.getbbox()); h = rd.randint(max(2, cao // 3), cao) if rd.random() < .72 else 0; w = max(2, round(t.width * h / t.height)) if h else rd.randint(2, 7)
        if h:
            q = np.asarray(t.resize((w, h), Image.BOX)); 
            for j in range(h):
                for i in range(w):
                    X, Y = x + i, hz - h + j
                    if 0 <= X < W and Y >= 0 and q[j, i, 3] > 128:
                        ng[Y, X] = (*q[j, i, :3], 255); sg = q[j, i, 2] > q[j, i, 0] + 18; dm[Y, X] = (255, 214, 130, 255) if sg and rd.random() < .55 else (*[int(v * k + b) for v, k, b in zip(q[j, i, :3], (.26, .3, .5), (8, 10, 26))], 255)
        x += w + (rd.randint(0, 2) if rd.random() < .5 else 0)


CO = (5.5, 7, 9, 12, 16, 22, 30)                       # mấy cỡ xe: một điểm ảnh bằng bao nhiêu điểm bản đồ
XE = ["car-1", "car-4", "car-7", "car-10", "car-12", "car-15", "bus-1", "npc-1", "npc-4", "npc-6", "xuong"]


def xe():
    """xe nhìn từ trên cao: xe LimeZu thu nhỏ. Mỗi hàng một chiếc, mỗi cột một cỡ, bốn khối cột: xuống, lên, trái, phải. Ô 26x26, xe đứng giữa đáy ô"""
    import map21
    O = 26; sh = Image.new("RGBA", (O * len(CO) * 4, O * len(XE)))
    for j, t in enumerate(XE):
        for h, ten in enumerate(("Down", "Up", "Left", "Right")):
            if t[:3] == "npc":
                im = Image.open(ROOT / f"art/final/vehicles/moto/{t}.png").convert("RGBA"); w = im.width // 8; q = {"Down": 2, "Up": 6, "Left": 4, "Right": 0}[ten]; im = im.crop((q * w, 0, q * w + w, im.height))
            elif t == "xuong":
                im = Image.open(map21.AN / f"Boat_1_{ten.lower()}_1_16x16.png").convert("RGBA"); im = im.crop((0, 0, 32 if ten in ("Down", "Up") else 64, im.height))
            else:
                k, i = t.split("-"); im = map21.pic(f"xe:{k.capitalize()}_{ten}_{i}").copy()
            im = im.crop(im.getbbox())
            for c, s in enumerate(CO):
                w, hh = max(1, round(im.width / s)), max(1, round(im.height / s)); w = max(w, 2) if s < 12 else w; b = im.resize((w, hh), Image.BOX); p = b.load()
                for y in range(hh):
                    for x in range(w):
                        r, g, bl, a = p[x, y]; p[x, y] = (r, g, bl, 255 if a > 100 else 0)
                sh.alpha_composite(b, ((h * len(CO) + c) * O + (O - w) // 2, j * O + O - hh))
    sh.save(OUT / "pho-xe.png"); print("xe", sh.size); return sh


def lam():
    G = the_gioi(); meta = {}; doc, sg = G[3], G[4]; print("duong doc", doc, "rong", G[1].shape)
    ngang = [y for y in range(71, 2176, BLK)]
    for ten, W, H, hz, s1, d0, yn, xc, cao in (("to", 320, 180, 40, 5.5, 26, 2010, sg + 620, 20), ("nho", 114, 30, 8, 13, 5, 2010, sg + 500, 6)):
        n, d = ve(W, H, hz, s1, d0, yn, xc, G); nha_xa(n, d, hz, cao); im = Image.new("RGBA", (W, H * 2)); im.paste(Image.fromarray(n), (0, 0)); im.paste(Image.fromarray(d), (0, H)); im.save(OUT / f"pho-{ten}.png")
        meta[ten] = dict(W=W, H=H, hz=hz, s1=s1, d0=d0, yn=yn, xc=xc, doc=doc, ngang=ngang)
    meta["co"] = CO; meta["soXe"] = len(XE); meta["song"] = sg; (OUT / "pho.json").write_text(json.dumps(meta), encoding="utf-8"); sx = xe()
    V = Image.new("RGB", (1300, 1100), (150, 190, 215)); y = 0
    for i, (ten, k) in enumerate((("to", 4), ("nho", 5))):
        im = Image.open(OUT / f"pho-{ten}.png"); h = im.height // 2
        if ten == "to":
            for j in (0, 1):
                q = im.crop((0, h * j, im.width, h * j + h)); b = Image.new("RGBA", q.size, (150, 190, 215, 255) if j == 0 else (18, 22, 58, 255)); b.alpha_composite(q); V.paste(b.convert("RGB").resize((q.width * 3, h * 3), 0), (0, j * 545))
        else:
            for j in (0, 1):
                q = im.crop((0, h * j, im.width, h * j + h)); b = Image.new("RGBA", q.size, (150, 190, 215, 255) if j == 0 else (18, 22, 58, 255)); b.alpha_composite(q); V.paste(b.convert("RGB").resize((q.width * 3, h * 3), 0), (965, j * 200))
    q = sx.resize((sx.width * 2, sx.height * 2), 0); B = Image.new("RGB", (q.width, q.height), (90, 88, 92)); B.paste(q, (0, 0), q); B.save(ROOT / "art/work/v22/soi/pho-xe.png")
    V.save(ROOT / "art/work/v22/soi/pho.png")


if __name__ == "__main__":
    lam()
