"""Animation người bằng code từ sprite đã duyệt (không cần Gemini).

Chạy:  python art/src/make_people_anim.py
Xuất:
  art/work/anim/ped-<kiểu>-walk/      (ANIM C1) 4 frame đi bộ cho 4 người đi bộ ở art/final/people/
  art/work/anim/shipper-handover/     (ANIM B2) 4 frame đưa túi hàng cho khách, từ shipper đứng (walk f1)
  mỗi thư mục: f0..f3.png, sheet.png, sheet.json, preview.gif; art/work/anim/people-anim_x8.png để xem chung

C1: dải chân = 5 hàng dưới cùng, chỉ trong bề ngang chân (tránh quang gánh, giỏ). Bước: chân trái nhấc lên 1 px,
    chân phải hạ xuống 1 px (frame 0), ngược lại ở frame 2; frame 1, 3 đứng thẳng. Gánh hàng nảy 1 px theo nhịp.
B2: tay phải (cột 10) đưa túi lên dần về phía trước (phía trên ảnh), frame cuối túi đã trao, tay vẫy.
"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]
WORK = ROOT / "art/work/anim"


def C(n):
    h = PAL[n]
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


OUTLINE = C("outline")
CLEAR = (0, 0, 0, 0)


def outline(im):
    p = im.load()
    W, H = im.size
    add = [(x, y) for y in range(H) for x in range(W) if not p[x, y][3] and any(
        0 <= nx < W and 0 <= ny < H and p[nx, ny][3] and p[nx, ny] != OUTLINE
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)))]
    for x, y in add:
        p[x, y] = OUTLINE
    return im


def save_anim(frames, out, fps, loop, doc, anchor):
    out.mkdir(parents=True, exist_ok=True)
    w, h = frames[0].size
    sheet = Image.new("RGBA", (w * len(frames), h), CLEAR)
    for i, f in enumerate(frames):
        f.save(out / f"f{i}.png")
        sheet.alpha_composite(f, (i * w, 0))
    sheet.save(out / "sheet.png")
    (out / "sheet.json").write_text(json.dumps(
        {"frames": len(frames), "frame_size": [w, h], "fps": fps, "loop": loop, "anchor": anchor, "_doc": doc},
        ensure_ascii=False, indent=2), encoding="utf-8")
    gif = []
    for f in frames * (2 if loop else 1):
        g = Image.new("RGBA", (w * 8, h * 8), (69, 67, 77, 255))
        g.alpha_composite(f.resize((w * 8, h * 8), Image.NEAREST))
        gif.append(g.convert("P"))
    gif[0].save(out / "preview.gif", save_all=True, append_images=gif[1:], duration=1000 // fps, loop=0)


# ---------- C1: người đi bộ ----------
def walk_frames(src, legs=5):
    W, H = src.size
    sp = src.load()
    hip = H - legs
    xs = [x for y in range(H - 3, H) for x in range(W) if sp[x, y][3]]
    x0, x1 = min(xs) - 1, max(xs) + 1
    cx = (x0 + x1) / 2

    def make(left, right, carry):
        im = Image.new("RGBA", (W, H + 1), CLEAR)
        p = im.load()
        for y in range(H):
            for x in range(W):
                if not sp[x, y][3]:
                    continue
                dy = 0
                if y >= hip and x0 <= x <= x1:
                    dy = left if x < cx else right
                elif y >= 7 and not (x0 <= x <= x1):
                    dy = carry
                ny = y + dy
                if 0 <= ny < H + 1:
                    p[x, ny] = sp[x, y]
        return outline(im)

    return [make(-1, 1, 1), make(0, 0, 0), make(1, -1, 1), make(0, 0, 0)]


# ---------- B2: đưa hàng ----------
def handover_frames(stand):
    PAD = 4
    W, H = stand.size
    base = Image.new("RGBA", (W, H + PAD), CLEAR)
    base.alpha_composite(stand, (0, PAD))
    bp = base.load()
    bag = {(x, y): bp[x, y] for y in range(13 + PAD, 16 + PAD) for x in range(10, 13)
           if bp[x, y][3] and bp[x, y] != OUTLINE}
    arm = {(10, y): bp[10, y] for y in range(10 + PAD, 13 + PAD)}
    sleeve, hand = C("metal-dark"), C("asphalt")

    def make(arm_top, bag_dy, with_bag, wave=False):
        im = base.copy()
        p = im.load()
        for (x, y) in list(bag) + list(arm):
            p[x, y] = CLEAR
        for y in range(13 + PAD, 17 + PAD):         # xoá viền túi cũ
            for x in range(10, 14):
                p[x, y] = CLEAR
        if arm_top is None:                          # tay buông, túi ở hông (frame 0)
            for (x, y), c in arm.items():
                p[x, y] = c
        else:
            for y in range(arm_top + 1, 10 + PAD):
                p[10, y] = sleeve
            hx = 11 if wave else 10
            p[hx, arm_top] = hand
            if wave:
                p[10, arm_top + 1] = sleeve
        if with_bag:
            for (x, y), c in bag.items():
                p[x, y + bag_dy] = c
        return outline(im)

    return [make(None, 0, True),
            make(6 + PAD, -7, True),
            make(2 + PAD, -11, True),
            make(4 + PAD, 0, False, wave=True)]


def main():
    allf = []
    for n in ("ped-nonla", "ped-man", "ped-girl", "ped-vendor"):
        src = Image.open(ROOT / f"art/final/people/{n}.png").convert("RGBA")
        fr = walk_frames(src)
        save_anim(fr, WORK / f"{n}-walk", 6, True,
                  "Người đi bộ về phía trên ảnh. f0 chân trái bước, f1 đứng, f2 chân phải bước, f3 đứng. "
                  "Đi hướng khác thì engine xoay. Gánh hàng nảy 1 px ở f0, f2.", [src.width // 2, src.height - 1])
        allf.append(fr)
    stand = Image.open(ROOT / "art/final/anim/shipper-walk-cycle/f1.png").convert("RGBA")
    ho = handover_frames(stand)
    save_anim(ho, WORK / "shipper-handover", 6, False,
              "Shipper đứng trước cửa khách (quay lưng về phía camera, mặt hướng lên trên). f0 cầm túi bên hông, "
              "f1 nâng túi, f2 đưa túi ra trước, f3 túi đã trao, tay vẫy. Lúc f2 -> f3 engine cho túi sang tay khách.",
              [7, ho[0].height - 3])
    allf.append(ho)
    Wt = max(sum(f.width + 3 for f in fr) for fr in allf) + 6
    Ht = sum(fr[0].height + 4 for fr in allf) + 4
    big = Image.new("RGBA", (Wt, Ht), (69, 67, 77, 255))
    y = 4
    for fr in allf:
        x = 4
        for f in fr:
            big.alpha_composite(f, (x, y))
            x += f.width + 3
        y += fr[0].height + 4
    big.resize((Wt * 8, Ht * 8), Image.NEAREST).save(WORK / "people-anim_x8.png")
    print("ok")


if __name__ == "__main__":
    main()
