"""Gà trống cỡ thật so với người (cao chừng 15 điểm, người cao 22): thu từ anim/rooster-side, mỗi ô lấy màu chiếm nhiều chỗ nhất rồi viền lại.
Ra: art/final/anim/ga-nho/f0..f5.png (0-3 chạy, 4 cúi mổ, 5 đứng). Chạy: python -X utf8 art/src/make_ga_nho.py"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "art/final/anim"; OUT = A / "ga-nho"
K = 2 / 3
INK = (58, 58, 80)


def thu(im):
    W, H = im.size; w, h = round(W * K), round(H * K); p = im.load(); o = Image.new("RGBA", (w + 2, h + 2)); q = o.load()
    for y in range(h):
        for x in range(w):
            x0, x1, y0, y1 = x / K, (x + 1) / K, y / K, (y + 1) / K; c = {}
            for j in range(int(y0), min(H, int(y1 + .999))):
                for i in range(int(x0), min(W, int(x1 + .999))):
                    a = max(0, min(i + 1, x1) - max(i, x0)) * max(0, min(j + 1, y1) - max(j, y0)); r = p[i, j]; k = None if r[3] < 128 else r[:3]
                    if k is not None and sum(k) < 110:
                        k = "vien"
                    c[k] = c.get(k, 0) + a
            hue = {k: v for k, v in c.items() if k not in (None, "vien")}; tot = sum(c.values())
            if c.get(None, 0) > tot * .56:
                continue
            if hue and sum(hue.values()) > tot * .30:   # có màu thì giữ màu, viền vẽ lại sau
                # mào, mỏ, chân là màu hiếm: ưu tiên
                best = max(hue, key=lambda k: hue[k] * (1.7 if (k[0] > 200 and k[1] > 170) or (k[0] > 180 and k[1] < 60) else 1)); q[x + 1, y + 1] = best + (255,)
            elif c.get("vien", 0) > tot * .45:
                q[x + 1, y + 1] = INK + (255,)
    for j in range(1, H - 1):                            # con mắt: điểm tối nằm gọn giữa mảng màu
        for i in range(1, W - 1):
            if p[i, j][3] > 128 and sum(p[i, j][:3]) < 200 and all(p[i + a, j + b][3] > 128 and sum(p[i + a, j + b][:3]) > 300 for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                q[int(i * K) + 1, int(j * K) + 1] = INK + (255,)
    vien = [(x, y) for y in range(o.height) for x in range(o.width) if not q[x, y][3] and any(0 <= x + a < o.width and 0 <= y + b < o.height and q[x + a, y + b][3] and q[x + a, y + b][:3] != INK and not (q[x + a, y + b][0] > 200 and q[x + a, y + b][1] > 170 and y + b > o.height - 5) for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    for x, y in vien:
        q[x, y] = INK + (255,)
    return o


def main():
    OUT.mkdir(parents=True, exist_ok=True); L = []
    for i in range(6):
        im = thu(Image.open(A / f"rooster-side/f{i}.png").convert("RGBA")); L.append(im)
    b = [m.getbbox() for m in L]; box = (min(t[0] for t in b), min(t[1] for t in b), max(t[2] for t in b), max(t[3] for t in b)); L = [m.crop(box) for m in L]
    for i, m in enumerate(L):
        m.save(OUT / f"f{i}.png")
    P = Image.new("RGB", (6 * 150 + 180, 180), (150, 128, 110))
    for i, m in enumerate(L):
        q = m.resize((m.width * 8, m.height * 8), 0); P.paste(q, (4 + i * 150, 176 - q.height), q)
    n = Image.open(A / "ped-chunam-idle-side/f0.png").convert("RGBA"); q = n.resize((n.width * 8, n.height * 8), 0); P.paste(q, (4 + 6 * 150, 176 - q.height), q); P.save(ROOT / "art/work/v22/soi/ga-nho.png"); print(L[0].size)


if __name__ == "__main__":
    main()
