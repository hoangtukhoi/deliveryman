"""Con chó cỏ của xóm, cỡ thật so với người (cao 15-16 điểm). Chấm tay từng điểm theo khung con chó Gemini vẽ
(art/raw/mg-gemini-v22/cho-chup.png, bản đó dài 28 điểm nên to gần bằng người). Không thu nhỏ, vì thu là mất nét.
Ra: art/final/anim/cho/f0..f8.png cùng một khổ 20x17, chân đứng giữa đáy khổ:
0-1 chạy ngang (đầu quay phải), 2-3 chạy xuống, 4-5 chạy lên, 6 đứng, 7 sủa, 8 ngồi. Chạy: python -X utf8 art/src/make_cho.py"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/final/anim/cho"
W, H = 20, 17
MAU = {"K": (58, 58, 80), "O": (233, 168, 91), "D": (196, 111, 65), "L": (248, 208, 148), "W": (250, 229, 197), "w": (214, 188, 157), "n": (150, 96, 80), "R": (225, 90, 90)}

DAU = """
...........K...K....
..KKK......KK.KDK...
.KLLLK.....KDKKDK...
KLODKLK....KDOOOOK..
KOK.KOK....KOOOKOK..
"""
CHAY0 = DAU + """
KODK.K....KOOOOOOOK.
.KDDKKKKKKOODLLLLLnK
..KOOOOODOOODDLLnnK.
..KOOOOOOOOOOWwKKK..
.KOOODOOOOOOOWK.....
KOOOKKLLOODOOwKKK...
KOKKDDKKWWKKOOKDDKK.
KK..KDK..KK..KOOKKOK
....KK........KKK.KK
....................
"""
CHAY1 = """
....................
...........K...K....
..KKK......KK.KDK...
.KLLLK.....KDKKDK...
KLODKLK....KDOOOOK..
KOK.KOK....KOOOKOK..
KODK.KKKKKKOOOOOOOK.
.KDDKOOOOOOODLLLLLnK
..KOOOOOOODODDLLnnK.
..KOOOOOOOOOOWwKKK..
..KOODOOOODOOWK.....
...KOOOKLLKOOwK.....
...KOOKDKKDOOKK.....
....KOOKDKOOKDK.....
.....KLOKLOKKDK.....
......KKKKK.KK......
"""
DUNG = """
...........K...K....
..KKK......KK.KDK...
.KLLLK.....KDKKDK...
.KODKLK....KDOOOOK..
.KOK.K.....KOOOKOK..
.KODKKKKKKKOOOOOOOK.
..KDOOOOOOOOODLLLLnK
..KOOOOOOOOOODDLnnK.
..KOOOOOOOOOOWwKKK..
..KOODOOOOODOOWK....
..KOOKLLLLWKOOK.....
..KOKDKKKKKKOKDK....
..KOKDK....KOKDK....
..KLLKK....KLLKK....
...KKK......KKK.....
"""
SUA = """
...........K...K....
..KKK......KKKDKKnK.
.KLLLK.....KDOOOOLLK
.KODKLK....KDOOKLLK.
.KOK.K.....KOOOLKRK.
.KODKKKKKKKOOODLKRK.
..KDOOOOOOOOOODDLLK.
..KOOOOOOOOOOODDKK..
..KOOOOOOOOOOWwK....
..KOODOOOOODOOWK....
..KOOKLLLLWKOOK.....
..KOKDKKKKKKOKDK....
..KOKDK....KOKDK....
..KLLKK....KLLKK....
...KKK......KKK.....
"""
NGOI = """
.........K...K......
.........KK.KDK.....
.........KDKKDK.....
.........KDOOOOK....
.........KOOOKOK....
........KOOOOOOOK...
........KOODLLLLnK..
.......KOOODDLnnK...
......KOOOOOWwKK....
.....KOOOOOOOWK.....
.....KOODOOOOWK.....
.KKKKOOODOOKOOK.....
.KLDKOOOOKDKOKDK....
.KLLDOOOOOKKOKDK....
..KKKKOLLLKKLLKK....
.....KKKKKK.KKK.....
"""
XUONG0 = """
.......KKK.
......KLLDK
KKK..KKKKDK
KDDK.KDDKDK
KDOOOODDKK.
.KOOOOOOKK.
.KOKOOKOKOK
.KLOOOOLKOK
..KLKKLKODK
..KKnnKDODK
.KOWWWWOOKK
.KOWWWWOOKK
.KDKWWKDKOK
..KOKKOOKK.
..KOK.KOK..
..KLK.KK...
..KKK......
"""
XUONG1 = """
...........
.......KKK.
......KLLDK
KKK..KKKKDK
KDDK.KDDKDK
KDOOOODDKK.
.KOOOOOOKK.
.KOKOOKOKOK
.KLOOOOLKOK
..KLKKLKODK
..KKnnKDODK
.KOWWWWOOKK
.KDWWWWDKOK
..KOKKOK.K.
..KOK.KOK..
...K..KLK..
......KKK..
"""
LEN0 = """
..KK....KK.
..KOK..KOK.
..KODKKDOK.
...KOOOOOK.
..KKLLLKOK.
.KLODDLKOK.
.KLKDKOKDK.
.KODKOOOOK.
KOOOOOOODK.
KOOLLOOODK.
KOOLLOOODK.
KODKKDODKK.
.KOK.KOKDK.
.KOK.KOKK..
.KLK.KDK...
.KDK..KK...
..KK.......
"""
LEN1 = """
...........
..KK....KK.
..KOK..KOK.
..KODKKDOK.
...KOOOOOK.
..KKLLLKOK.
.KLODDLKOK.
.KLKDKOKDK.
.KODKOOOOK.
KOOOOOOODK.
KOOLLOOODK.
KODKKDOODK.
.KDK.KOKDK.
.KOK.KOKK..
..K..KLK...
.....KDK...
......KK...
"""


def ve(chu, can=0):
    """chữ -> hình 20x17, đáy sát đáy khổ. can: dời ngang cho chân đứng giữa khổ"""
    L = [r for r in chu.split("\n") if r]; w = max(map(len, L)); im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); P = im.load(); ox = (W - w) // 2 + can; oy = H - len(L)
    for y, r in enumerate(L):
        for x, k in enumerate(r):
            if k != "." and 0 <= x + ox < W and y + oy >= 0:
                P[x + ox, y + oy] = MAU[k] + (255,)
    return im


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True); F = [ve(t) for t in (CHAY0, CHAY1, XUONG0, XUONG1, LEN0, LEN1, DUNG, SUA, NGOI)]
    for i, f in enumerate(F):
        f.save(OUT / f"f{i}.png")
    t = Image.new("RGBA", (len(F) * 22 + 40, 30), (120, 120, 128, 255))
    for i, f in enumerate(F):
        t.alpha_composite(f, (i * 22 + 1, 8))
    p = Image.open(ROOT / "art/final/anim/ped-man-idle-side/f0.png").convert("RGBA"); t.alpha_composite(p, (len(F) * 22 + 2, 25 - p.height)); t.resize((t.width * 6, t.height * 6), 0).convert("RGB").save(ROOT / "art/work/v22/soi2/mg/cho.png"); print(len(F), "khung chó")
