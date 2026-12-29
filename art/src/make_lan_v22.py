"""Con lân múa Trung Thu (2.1.1): Gemini vẽ (Nano Banana, 2026-12-29), đúng lưới điểm ảnh nên lấy nguyên từng điểm, không thu nhỏ.

Chạy:  python -X utf8 art/src/make_lan_v22.py     -> art/final/fest/lion0..3.png, lion-b0..3.png (con vàng: đổi màu từ con đỏ)
- raw/lan-gemini-v22/lan-1x.png: tờ 128 x 128, bốn khung 64 x 64: đứng, ngóc đầu, bước, rạp xuống
- gom về một bảng màu, viền đổi sang màu viền chung của đồ lễ; bớt vài hàng ở ống chân cho vừa vóc người trong game (người cao 22 điểm)
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
RAW, OUT = ROOT / "art/raw/lan-gemini-v22/lan-1x.png", ROOT / "art/final/fest"
C = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
# màu Gemini dùng -> (con đỏ, con vàng)
PAL = {
    (54, 45, 78): ("3a3a50", "3a3a50"),      # viền
    (78, 45, 51): ("4e2d3a", "4e2d3a"), (93, 60, 79): ("5d3c4f", "5d3c4f"),   # giày, trong miệng
    (114, 41, 60): ("72293c", "8a4a2c"), (157, 37, 48): ("9d2530", "b8702c"), (182, 38, 66): ("b62642", "d98f30"),
    (224, 53, 53): ("e03535", "f6be3e"), (232, 85, 52): ("e85534", "ffd86a"),  # vải
    (210, 114, 45): ("d2722d", "a83040"), (228, 138, 39): ("e48a27", "c93a40"), (243, 163, 54): ("f3a336", "d83c3c"), (253, 197, 77): ("fdc54d", "ff7a5c"),  # chỉ thêu, sừng
    (251, 236, 210): ("fbecd2", "fbecd2"), (227, 202, 171): ("e3caab", "e3caab"), (211, 176, 148): ("d3b094", "d3b094"), (192, 155, 129): ("c09b81", "c09b81"), (170, 123, 107): ("aa7b6b", "aa7b6b"), (125, 94, 89): ("7d5e59", "7d5e59"),  # lông
    (128, 126, 149): ("807e95", "807e95"), (183, 192, 215): ("b7c0d7", "b7c0d7"), (242, 243, 246): ("f2f3f6", "f2f3f6"),  # gương trên trán
}
KEYS = np.array(list(PAL))


def khung(im, k, bo):
    """khung k, bỏ các hàng trong bo (tính theo khung 64 điểm); trả về mảng chỉ số màu, -1 là trong suốt"""
    a = np.asarray(im.crop((k % 2 * 64, k // 2 * 64, k % 2 * 64 + 64, k // 2 * 64 + 64))).astype(int)
    a = np.delete(a, bo, axis=0)
    i = ((a[..., None, :3] - KEYS[None, None]) ** 2).sum(-1).argmin(-1)
    i[a[..., 3] == 0] = -1
    return i


def ve(i, cot):
    o = np.zeros((*i.shape, 4), np.uint8)
    cs = np.array([(*C(v[cot]), 255) for v in PAL.values()], np.uint8)
    o[i >= 0] = cs[i[i >= 0]]
    return Image.fromarray(o)


BO = [[], [], [], []] if "--goc" in sys.argv else [[49, 50, 51, 52], [47, 48, 50, 51], [46, 47, 48, 49], [45, 46]]


def luoi(p, n):
    """ảnh chụp tờ hình Gemini (đã phóng đều): lấy điểm giữa từng ô ra tờ n x n điểm, nền hồng tím thành trong suốt"""
    a = np.asarray(Image.open(p).convert("RGB")).astype(int); s = a.shape[0] / n; g = np.zeros((n, n, 3), int)
    for y in range(n):
        for x in range(n):
            cy, cx = int((y + .5) * s), int((x + .5) * s)
            g[y, x] = np.median(a[cy - 1:cy + 2, cx - 1:cx + 2].reshape(-1, 3), axis=0)
    nen = (g[..., 0] > 190) & (g[..., 2] > 190) & (g[..., 1] < 150)
    return np.dstack([g, np.where(nen, 0, 255)])


def gom(a, tol=26, vien="3a3a50"):
    """gom các màu gần nhau về một màu (màu nào nhiều điểm hơn thì giữ), màu sẫm nhất đổi thành màu viền chung"""
    m = a[..., 3] > 0; px = [tuple(c) for c in a[m][:, :3]]; dem = {}
    for c in px:
        dem[c] = dem.get(c, 0) + 1
    giu = []
    for c, n in sorted(dem.items(), key=lambda t: -t[1]):
        k = next((g for g in giu if sum((g[0][i] - c[i]) ** 2 for i in range(3)) < tol * tol), None)
        if k is None:
            giu.append([np.array(c, float), n])
        else:
            k[0] = (k[0] * k[1] + np.array(c) * n) / (k[1] + n); k[1] += n
    pal = np.array([g[0] for g in giu]); i = ((a[m][:, None, :3] - pal[None]) ** 2).sum(-1).argmin(1)
    toi = int(pal.sum(1).argmin()); pal = np.rint(pal).astype(int); pal[toi] = C(vien)
    o = np.zeros(a.shape, np.uint8); o[m] = np.dstack([pal[i][None], np.full((1, len(i), 1), 255)])[0]
    return Image.fromarray(o), len(pal)


def ong_dia(out=OUT):
    """Ông Địa đeo mặt nạ cầm quạt đi trước con lân: bốn khung 32 x 32"""
    im, n = gom(luoi(ROOT / "art/raw/lan-gemini-v22/ong-dia-chup.png", 64))
    for k in range(4):
        f = im.crop((k % 2 * 32, k // 2 * 32, k % 2 * 32 + 32, k // 2 * 32 + 32)); b = f.getbbox()
        o = Image.new("RGBA", (34, 32)); a = np.asarray(f)[..., 3] > 0
        chan = np.where(a[b[3] - 5:b[3]].any(0))[0]              # giữa hai bàn chân nằm giữa hình, bốn khung không bị xê dịch
        o.alpha_composite(f.crop((0, b[1], 32, b[3])), (max(0, 17 - int(round((chan.min() + chan.max()) / 2))), 32 - (b[3] - b[1])))
        o.save(out / f"ong-dia{k}.png")
    print("ông Địa", n, "màu")


def main(out=OUT):
    ong_dia(out)
    im = Image.open(RAW)
    for k in range(4):
        i = khung(im, k, BO[k])
        ys = np.where((i >= 0).any(1))[0]
        i = i[: ys.max() + 1]                                   # chân chạm đáy hình
        full = np.full((58, 64), -1); full[58 - i.shape[0]:] = i[-58:] if i.shape[0] > 58 else i
        for cot, ten in ((0, "lion"), (1, "lion-b")):
            ve(full, cot).save(out / f"{ten}{k}.png")
    print("4 khung x 2 con, 64 x 58")


if __name__ == "__main__":
    main()
