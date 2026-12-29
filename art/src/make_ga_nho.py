"""Con Đại Ca cỡ thật so với người: cao 16-17 điểm, người cao 22-26. Chấm tay từng điểm theo khung con gà Gemini vẽ
(art/raw/lan-gemini-v22/dai-ca-chup.png, bản đó cao 21 điểm nên đứng gần bằng người). Không thu nhỏ, vì thu là mất nét.
Ra: art/final/anim/ga-nho/f0..f6.png cùng một khổ 21x18, chân đứng giữa khổ (0-3 đi, 4 cúi mổ, 5 đứng, 6 gáy). Chạy: python -X utf8 art/src/make_ga_nho.py"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "art/final/anim"; OUT = A / "ga-nho"
W, H = 21, 18
MAU = {"K": (58, 58, 80), "R": (225, 39, 43), "D": (176, 26, 38), "G": (243, 121, 37), "g": (54, 125, 95), "O": (254, 191, 53), "o": (37, 76, 81)}

# thân đứng: mồng, đầu, cổ cam, cánh đỏ, đuôi xanh. Chân để riêng cho dễ bước
THAN = """
............K....
..........KKRK...
.........KRRRRK..
.........KDGGDK..
..KKK....KGRKROK.
.KgggK...KGRRROOK
KgKKggK.KGGGDRK..
KKggogK.KGGGDRRK.
.KggooKKDRGGGDK..
KgoKoDDRRRDGRRK..
KoKgKDRRRRKRRRK..
K.KoKRRDRDKRRDK..
...KKKDDDKDDDK...
.....KKDDDDDK....
"""
CHAN = {
    "dung": """
.......GK.GK.....
......OOK.OOK....
""",
    "xa": """
......GK...GK....
.....OOK....OOK..
""",
    "gan": """
.....GK.GK.......
......K.GK.......
.......OOK.......
""",
    "nhac": """
.......GK..GKO...
.......GK...K....
......OOK........
""",
}
MO = """
..KKK.............
.KgggK............
KoKKggK...........
.KKgogK...........
KgKggoKKKK........
KoKgooRRRRKK..K...
.KKoDDRRRRRGKKRK..
..KKRRRRRRGGGDRRK.
...KRRDRRKGGGGDRRK
...KDKDRRKDGGRRGRK
....KDKKKDDGGRKGK.
....KKDDDDDKKRROK.
......GKKGK.KRKOK.
......GK.GK..K.K..
.....OOK.OOK......
"""
GAY = """
...........KKK...
.........KKRRK...
.........KRRDK.KK
.........KRDRRKOK
.........KGRKROK.
..........KRRROOK
..KKK.....KGRRRK.
.KgggK...KGGDRRK.
KgKKggK..KGGGDRK.
KKggogK.KGGGGDK..
.KggooKKDRGGGGK..
KgoKoDDRRRDGRRRK.
KoKgKDRRRRKRRRRK.
K.KoKRRDRDKRRDK..
...KKKDDDKDDDK...
.....KKDDDDDK....
.......GK.GK.....
......OOK.OOK....
"""


def ve(s, chan=None):
    L = s.strip("\n").split("\n") + (CHAN[chan].strip("\n").split("\n") if chan else []); w = max(map(len, L)); o = Image.new("RGBA", (W, H)); x0 = 1; y0 = H - len(L)
    for y, r in enumerate(L):
        for x, k in enumerate(r):
            if k != ".":
                o.putpixel((x0 + x, y0 + y), MAU[k] + (255,))
    return o


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    L = [ve(THAN, "xa"), ve(THAN, "nhac"), ve(THAN, "xa"), ve(THAN, "gan"), ve(MO), ve(THAN, "dung"), ve(GAY)]
    for i, m in enumerate(L):
        m.save(OUT / f"f{i}.png")
    n = [Image.open(A / p).convert("RGBA") for p in ("ped-chunam-idle-side/f0.png", "ped-bena-idle-down/f0.png")]; P = Image.new("RGB", (7 * 176 + 330, 250), (150, 128, 110)); x = 4
    for m in L + n:
        q = m.resize((m.width * 8, m.height * 8), 0); P.paste(q, (x, 240 - q.height), q); x += q.width + 8
    P.save(ROOT / "art/work/v22/soi2/ga/ga-nho.png"); print(L[0].size, [m.getbbox() for m in L], [m.size for m in n])


if __name__ == "__main__":
    main()
