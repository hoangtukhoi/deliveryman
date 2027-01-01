"""Chân dung cho khách thường (bản 2.0): đổi màu áo/tóc từ chân dung Gemini có sẵn, để mỗi tên khách có một mặt riêng khớp giới tính và tuổi.
  python -X utf8 art/src/make_portrait_variants_v20.py          -> art/work/v20/portrait/sheet.png (xem trước)
  python -X utf8 art/src/make_portrait_variants_v20.py --final  -> ghi thêm vào art/final/people/portraits
Bảng khách: Data.Customers (Data.cs)."""
import sys
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
P = ROOT / "art/final/people/portraits"
OUT = ROOT / "art/work/v20/portrait"
H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
HAIR = [H(x) for x in ("2e2c35", "2a2026", "45434d", "5e5c66", "6b4130", "6e2e26", "a56b4b", "79493d", "57302a", "401c1c", "9f6551", "51231e")]
RED = [H("a4493a"), H("7a1f2b")]  # sợi tóc bắt sáng của chân dung Ngọc

# id: (gốc, gốc lúc buồn, {màu áo cũ: mới}, y bắt đầu áo, {màu tóc cũ: mới}, {màu đổi ở mọi chỗ})
BROWN = {"2e2c35": "6b4130", "45434d": "8a5a40", "5e5c66": "a8744f", "2a2026": "4a2a22"}
BLACK = {"6b4130": "2e2c35", "6e2e26": "2a2026", "a56b4b": "45434d", "79493d": "3a3843", "57302a": "2e2c35", "401c1c": "1f1a24", "9f6551": "5e5c66", "51231e": "2a2026"}
V = {
    "truc": ("tram", "tram-sad", {"f7f4ee": "bfe8d2"}, 54, {}, {"1b9a8a": "ea98a4"}),
    "ngan": ("ngoc", "ngoc-sad", {"ea98a4": "b9a4e6", "a4493a": "6a53a5", "7a1f2b": "43307a"}, 61, {**BLACK, "a4493a": "5e5c66", "7a1f2b": "2a2026"}, {"ea98a4@56": "b9a4e6"}),
    "my": ("co-gai", "co-gai-sad", {"f6df92": "9cc7ee", "e0a47c": "6f9bd0", "a56b4b": "46699c"}, 58, {}, {"f6df92": "9cc7ee"}),
    "duy": ("khang", "khang-sad", {"54606b": "d0504a", "45434d": "9a3434", "2e2c35": "5e1f24"}, 54, {}, {}),
    "bao": ("minh", "minh-sad", {"a3d6e6": "7cc08a", "8996a1": "4f8f62", "54606b": "2f5e40"}, 50, {}, {}),
    "long": ("con-trai", "con-trai-sad", {"f7f4ee": "e08a3c", "c3ccd3": "b5642a", "e9e6df": "e08a3c", "7d7b84": "7a3f1c", "a3a1a8": "b5642a", "8996a1": "b5642a"}, 50, BROWN, {"1f1a24<27": "4a2a22", "2e2c35<27": "6b4130", "2a2026<27": "4a2a22", "45434d<27": "8a5a40"}),
    "lan": ("co-gai", "co-gai-sad", {}, 58, BROWN, {}),
    "thao": ("me-be-na", "khach-nu-sad", {"f7f4ee": "f3a892", "c3ccd3": "cc7763", "e9e6df": "f3a892"}, 52, {}, {}),
    "vy": ("khach-nu", "khach-nu-sad", {"f7f4ee": "c9e8b4", "c3ccd3": "8cba7c", "e9e6df": "c9e8b4"}, 52, BROWN, {}),
    "loan": ("me-be-na", "khach-nu-sad", {"f7f4ee": "f2d06b", "c3ccd3": "c99a3c", "e9e6df": "f2d06b"}, 52, {}, {}),
    "khoa": ("con-trai", "con-trai-sad", {"f7f4ee": "4a72a8", "c3ccd3": "35568a", "e9e6df": "4a72a8", "7d7b84": "26406b", "a3a1a8": "35568a", "8996a1": "35568a"}, 50, {}, {}),
    "phuc": ("khach-nam", "khach-nam-sad", {"54606b": "4f8f5a", "45434d": "33663f"}, 54, {}, {}),
    "dung": ("con-trai", "con-trai-sad", {"f7f4ee": "d9b36c", "c3ccd3": "b08643", "e9e6df": "d9b36c", "7d7b84": "7d5a2a", "a3a1a8": "b08643", "8996a1": "b08643"}, 50, {}, {}),
    "co-ut": ("di-nga", "di-nga-sad", {"c14d2b": "1b9a8a", "8c6040": "8fd6c4", "753519": "0f5c53"}, 50, BLACK, {}),
    "co-ba": ("me-ngoc", "me-ngoc-sad", {"7c48a8": "5b8a45", "b8607a": "f2c84f", "4a2a66": "35552a"}, 50, {"45434d": "7d7b84", "2e2c35": "5e5c66", "5e5c66": "a3a1a8", "2a2026": "45434d"}, {}),
    "tu-rau": ("chu-nam", "chu-nam-sad", {"54606b": "9a6a3c", "45434d": "7a4f2a", "2e2c35": "a83a32", "5e5c66": "c8594e", "7d7b84": "e08a7a"}, 54, {"7d7b84": "45434d", "5e5c66": "2e2c35", "a3a1a8": "5e5c66", "8996a1": "5e5c66"}, {}),
    "ong-sau": ("ong-cu", "ong-cu-sad", {"a3d6e6": "b58a5a", "8996a1": "8a6240", "54606b": "5e4028"}, 50, {}, {}),
    # nhân vật phụ trong code trước giờ dùng chung mặt "khach-nam"/"khach-nu"/"ong-cu": bảng tên -> mặt ở Data.NameFaces
    "co-dau": ("tram", "tram-sad", {"f7f4ee": "f3f8f6", "f5cfa8": "d5e8e2", "b88a35": "a9c9c2", "6b4130": "7fa39c"}, 54, {}, {"1b9a8a": "f3f8f6", "f5cfa8": "cfe6de", "e0a47c": "a9cbc3", "cf7356": "8fb4ac", "a56b4b": "7fa39c", "a4493a": "b0606c"}),
    "co-tu": ("me-ngoc", "me-ngoc-sad", {"7c48a8": "d9772b", "b8607a": "3b2a4a", "4a2a66": "8a4416"}, 50, {}, {}),
    "co-qua": ("di-nga", "di-nga-sad", {"c14d2b": "c23b3b", "8c6040": "f7f4ee", "753519": "7a2020"}, 50, BLACK, {}),
    "co-den": ("me-ngoc", "me-ngoc-sad", {"7c48a8": "3f5f9f", "b8607a": "f2c84f", "4a2a66": "26395f"}, 50, {}, {}),
    "cuu-hoa": ("con-trai", "con-trai-sad", {"f7f4ee": "c9412f", "c3ccd3": "95291f", "e9e6df": "c9412f", "7d7b84": "6b1c17", "a3a1a8": "95291f", "8996a1": "95291f"}, 50, {}, {}),
    "noel": ("ong-cu", "ong-cu-sad", {"a3d6e6": "cc3a3a", "8996a1": "922626", "54606b": "5e1a1a"}, 50, {}, {}),
    "ong-tau": ("ong-cu", "ong-cu-sad", {"a3d6e6": "4a6a9c", "8996a1": "33507c", "54606b": "22365a"}, 50, {}, {}),
    "ong-tu": ("ong-cu", "ong-cu-sad", {"a3d6e6": "6d6a78", "8996a1": "504d5b", "54606b": "33313c"}, 50, {}, {}),
    "nam-leu": ("chu-bay", "chu-bay-sad", {"a56b4b": "3f8a7a", "6b4130": "2c6458"}, 54, {}, {}),
    "chu-ba": ("chu-bay", "chu-bay-sad", {"a56b4b": "7d8792", "6b4130": "54606b"}, 54, {}, {}),
    "be-gai": ("be-na", "be-na-sad", {"f7f4ee": "f6c6d2", "c3ccd3": "d98ea2", "e9e6df": "f6c6d2", "ec6a50": "f6df92"}, 52, {}, {}),
    "ninja-lead": ("an-danh", "an-danh-sad", {}, 0, {}, {"2e2c35": "7fb4d8", "2a2026": "5a8fb8", "45434d": "a9d3ec", "5e5c66": "cfe8f5"}),
    "cau-ba": ("sau-ky", "sau-ky-sad", {"4a4859": "f7f4ee", "23222c": "c3ccd3", "1f1e28": "a3a1a8", "3a3846": "e9e6df", "292834": "c3ccd3", "2f2d3a": "c3ccd3", "14141b": "7d7b84", "181820": "7d7b84", "262530": "a3a1a8"}, 50, {}, {}),
    # bản 2.1.2, chuyện đường hoa với chuyện âm nhạc (ChuyenLe.cs)
    "ba-tam": ("me-ngoc", "me-ngoc-sad", {"7c48a8": "8a6ab8", "b8607a": "f7f4ee", "4a2a66": "55407c"}, 50, {"45434d": "a3a1a8", "2e2c35": "7d7b84", "5e5c66": "c3ccd3", "2a2026": "5e5c66"}, {}),
    "ba-duy": ("con-trai", "con-trai-sad", {"f7f4ee": "9c7a5c", "c3ccd3": "745840", "e9e6df": "9c7a5c", "7d7b84": "523c2c", "a3a1a8": "745840", "8996a1": "745840"}, 50, {"45434d": "8996a1", "5e5c66": "a3a1a8", "2e2c35": "54606b", "2a2026": "45434d"}, {}),
}


def hair_mask(im, more=()):
    """vùng tóc: các điểm màu tóc dính liền nhau tính từ đỉnh đầu (mắt, lông mày không dính nên không bị đổi)"""
    px, (w, h) = im.load(), im.size
    ok = lambda x, y: 0 <= x < w and 0 <= y < h and px[x, y][3] > 127 and (px[x, y][:3] in HAIR or px[x, y][:3] in more)
    seed = [(x, y) for y in range(h // 3) for x in range(w) if ok(x, y)][:40]
    seen, st = set(seed), list(seed)
    while st:
        x, y = st.pop()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            q = (x + dx, y + dy)
            if q not in seen and ok(*q):
                seen.add(q)
                st.append(q)
    return seen


def make(src, shirt, y0, hair, any_):
    im = Image.open(P / f"portrait-{src}.png").convert("RGBA")
    px, (w, h) = im.load(), im.size
    hm = hair_mask(im, [H(k) for k in hair if H(k) not in HAIR]) if hair else set()
    a, b = ({H(k): H(v) for k, v in d.items()} for d in (shirt, hair))
    c = {H(k): (H(v), int(k[7:] or 0) if k[6:7] != "<" else 0, int(k[7:]) if k[6:7] == "<" else 999) for k, v in any_.items()}  # "màu@y": chỉ đổi từ dòng y trở xuống, "màu<y": chỉ đổi phía trên dòng y
    out = im.copy()
    o = out.load()
    for y in range(h):
        for x in range(w):
            r, g, bl, al = px[x, y]
            k = (r, g, bl)
            if al < 128:
                continue
            if (x, y) in hm and k in b:
                o[x, y] = b[k] + (al,)
            elif y >= y0 and k in a and (x, y) not in hm:
                o[x, y] = a[k] + (al,)
            elif k in c and c[k][1] <= y < c[k][2]:
                o[x, y] = c[k][0] + (al,)
    return out


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    sheet = Image.new("RGB", (8 * 166, (len(V) + 7) // 8 * 352), (60, 58, 66))
    for i, (k, (a, b, shirt, y0, hair, any_)) in enumerate(V.items()):
        for j, s in enumerate((a, b)):
            im = make(s, shirt, y0, hair, any_)
            if "--final" in sys.argv:
                im.save(P / (f"portrait-{k}" + ("-sad" if j else "") + ".png"))
            sheet.paste(im.resize((160, 160), 0), ((i % 8) * 166 + 3, (i // 8 * 2 + j) * 176 + 8), im.resize((160, 160), 0))
    sheet.save(OUT / "sheet.png")
    print(len(V), "khách", OUT / "sheet.png")
