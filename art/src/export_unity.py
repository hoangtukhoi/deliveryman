"""Đưa asset final sang project Unity + nướng font tiếng Việt.

Chạy:  python art/src/export_unity.py
Ra:    unity/ShipperSaiGon/Assets/Resources/Art/...   (bản chép của art/final, bỏ ảnh *_ref và mock)
       unity/ShipperSaiGon/Assets/Resources/Art/fonts/ui10|ui12|ui24 x2|x3|x4.bytes (chữ mịn), font12.png + .txt (logo)

Chạy lại mỗi khi art/final thay đổi. Unity tự nhập lại (Assets/Editor/PixelArtImporter.cs đặt lọc Point, không nén).
Font: Be Vietnam Pro (OFL, art/fonts/), cỡ chữ ở SMOOTH; logo menu dùng Fusion Pixel 12px, mỗi ký tự một ô trong bảng.
"""
import json
import sys
import shutil
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
FINAL = ROOT / "art/final"
DST = ROOT / "unity/ShipperSaiGon/Assets/Resources/Art"

VN = "ÀÁẢÃẠĂẰẮẲẴẶÂẦẤẨẪẬĐÈÉẺẼẸÊỀẾỂỄỆÌÍỈĨỊÒÓỎÕỌÔỒỐỔỖỘƠỜỚỞỠỢÙÚỦŨỤƯỪỨỬỮỰỲÝỶỸỴ"
CHARS = "".join(chr(c) for c in range(32, 127)) + VN + VN.lower() + "★☆·…–—•→←↑↓%"


def copy_art():
    if DST.exists():
        for p in DST.rglob("*"):
            if p.is_file() and not p.name.endswith(".meta") and "fonts" not in p.parts:
                p.unlink()
    n = 0
    for p in FINAL.rglob("*"):
        if not p.is_file() or p.suffix not in (".png", ".json"):
            continue
        if p.name.endswith("_ref.png") or "mock" in p.parts or p.name == "preview.gif":
            continue
        rel = p.relative_to(FINAL)
        out = DST / rel
        out.parent.mkdir(parents=True, exist_ok=True)
        if p.suffix == ".json":
            pass  # Unity đọc .json như TextAsset
        shutil.copy2(p, out)
        n += 1
    return n


OVERRIDE = ROOT / "art/override"


def prune():
    """Ảnh đã bỏ khỏi art/final: xoá .meta mồ côi và thư mục rỗng trong Resources/Art (giữ fonts)."""
    k = 0
    for m in list(DST.rglob("*.meta")):
        if "fonts" in m.parts:
            continue
        if not m.with_suffix("").exists():
            m.unlink(); k += 1
    for d in sorted((p for p in DST.rglob("*") if p.is_dir()), key=lambda q: -len(q.parts)):
        if "fonts" not in d.parts and not any(d.iterdir()):
            d.rmdir()
            mm = d.with_name(d.name + ".meta")
            if mm.exists():
                mm.unlink()
            k += 1
    if k:
        print(f"dọn {k} .meta / thư mục thừa")


def copy_override():
    """Ảnh sửa tay: art/override/<đường dẫn như trong art/final> chép đè lên bản xuất (script sinh ảnh chạy lại
    cũng không mất). Sửa khung lẻ anim/<bộ>/fN.png thì sheet.png của bộ đó được ghép lại từ các khung."""
    if not OVERRIDE.exists():
        return 0
    n, sheets = 0, set()
    for p in OVERRIDE.rglob("*"):
        if not p.is_file() or p.suffix not in (".png", ".json"):
            continue
        rel = p.relative_to(OVERRIDE)
        fin = ROOT / "art/final"
        if not (fin / rel.parts[0]).exists() and (fin / "anim" / rel).parent.exists():
            rel = Path("anim") / rel  # quên "anim/" ở đầu: bộ khung nằm trong art/final/anim
        out = DST / rel
        out.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(p, out)
        n += 1
        if p.stem[:1] == "f" and p.stem[1:].isdigit() and (out.parent / "sheet.png").exists():
            sheets.add(out.parent)
    for d in sheets:
        fs = sorted(d.glob("f*.png"), key=lambda q: int(q.stem[1:]) if q.stem[1:].isdigit() else 999)
        fs = [Image.open(q).convert("RGBA") for q in fs if q.stem[1:].isdigit()]
        w, h = fs[0].size
        st = Image.new("RGBA", (w * len(fs), h))
        for i, f in enumerate(fs):
            st.alpha_composite(f.crop((0, 0, w, h)), (i * w, 0))
        st.save(d / "sheet.png")
    if n:
        print(f"override: {n} ảnh sửa tay, ghép lại {len(sheets)} sheet")
    return n


def build_font(size):
    font = ImageFont.truetype(str(ROOT / f"art/fonts/fusion-pixel-{size}px-proportional-latin.ttf"), size)
    asc, desc = font.getmetrics()
    top = 1  # Ấ, Ề, Ổ... cao hơn ô 1 px: chừa thêm, nếu không đỉnh dấu lem xuống đáy chữ ở hàng trên
    lh = asc + desc + top
    glyphs = {}
    cols = 32
    cw = size + 4
    rows = (len(CHARS) + cols - 1) // cols
    atlas = Image.new("L", (cols * cw, rows * lh), 0)
    d = ImageDraw.Draw(atlas)
    for i, ch in enumerate(CHARS):
        x, y = (i % cols) * cw, (i // cols) * lh
        assert font.getbbox(ch)[1] >= -top and font.getbbox(ch)[3] <= asc + desc, ch
        d.text((x, y + top), ch, font=font, fill=255)
        adv = int(round(font.getlength(ch)))
        glyphs[ch] = [x, y, adv]
    atlas = atlas.point(lambda v: 255 if v > 127 else 0)
    rgba = Image.new("RGBA", atlas.size, (255, 255, 255, 0))
    rgba.putalpha(atlas)
    out = DST / "fonts"
    out.mkdir(parents=True, exist_ok=True)
    rgba.save(out / f"font{size}.png")
    # dạng chữ đơn giản cho C# đọc: dòng 1 "line_height cell_w phần_chừa_trên", mỗi dòng sau "mã_unicode x y bề_rộng"
    lines = [f"{lh} {cw} {top}"] + [f"{ord(ch)} {x} {y} {adv}" for ch, (x, y, adv) in glyphs.items()]
    (out / f"font{size}.txt").write_text("\n".join(lines), encoding="utf-8")
    return len(glyphs)


# chữ mịn: tên -> (file, cỡ chữ theo pixel 640x360, vạch chân chữ tính từ y, font pixel thay cho ký tự thiếu như sao và mũi tên)
SMOOTH = {"ui10": ("Medium", 10.5, 11, 10), "ui12": ("Bold", 12.5, 13, 12), "ui24": ("Bold", 25, 26, 12),
          "ui13": ("Medium", 12.5, 13, 12)}  # ui13: lời thoại
SCALES = (2, 3, 4)  # màn hình phóng 640x360 lên mấy lần thì dùng bản nướng ở mức đó
PIXEL = True  # 2026-12-14: người chơi chọn lại font pixel Fusion Pixel cho mọi chữ (đẹp hơn chữ mịn trên màn to); False = Be Vietnam Pro


def build_smooth(name, scale):
    """Be Vietnam Pro (OFL) khử răng cưa -> Resources/Art/fonts/<tên>x<mức>.bytes, đọc bởi PFont (Pix.cs).
    int16 LE: số ký tự; mỗi ký tự: mã, bề rộng tiến x64 (theo pixel 640x360), ox, oy (từ điểm đặt chữ), w, h; rồi w*h byte nét + w*h byte viền."""
    weight, size, base, fb = SMOOTH[name]
    font = ImageFont.truetype(str(ROOT / f"art/fonts/BeVietnamPro-{weight}.ttf"), size * scale)
    ref = ImageFont.truetype(str(ROOT / f"art/fonts/BeVietnamPro-{weight}.ttf"), 1000)
    pk = size / (10.5 if fb == 10 else 12.5)
    pix = ImageFont.truetype(str(ROOT / f"art/fonts/fusion-pixel-{fb}px-proportional-latin.ttf"), fb * round(pk) * scale)
    miss = "★☆→←↑↓"
    if PIXEL:  # mọi ký tự vẽ bằng font pixel, 1 px font = 1 px màn 640x360 (tiêu đề to: 2 px)
        pix = ImageFont.truetype(str(ROOT / f"art/fonts/fusion-pixel-{fb}px-proportional-latin.ttf"), fb * max(1, round(size / fb)) * scale)
        miss = CHARS
    o = max(1, round(scale * .7))  # bề dày viền
    blob = [np.array([len(CHARS)], "<i2").tobytes()]
    for ch in CHARS:
        f = pix if ch in miss else font
        adv = pix.getlength(ch) / scale if ch in miss else ref.getlength(ch) * size / 1000
        l, t, rr, b = f.getbbox(ch, anchor="ls")
        w, h = max(0, rr - l), max(0, b - t)
        if w == 0 or h == 0 or ch == " ":
            blob.append(np.array([ord(ch), round(adv * 64), 0, 0, 0, 0], "<i2").tobytes())
            continue
        p = o + 2
        im = Image.new("L", (int(w) + p * 2, int(h) + p * 2), 0)
        ImageDraw.Draw(im).text((p - l, p - t), ch, font=f, fill=255, anchor="ls")
        a = np.asarray(im).astype(int)
        if PIXEL:
            a = np.where(a > 127, 255, 0)  # nét pixel sắc, không khử răng cưa
        out = np.zeros_like(a)
        for dy in range(-o, o + 1):
            for dx in range(-o, o + 1):
                if dx * dx + dy * dy <= o * o + 1:
                    out = np.maximum(out, np.roll(a, (dy, dx), (0, 1)))
        head = [ord(ch), round(adv * 64), int(l) - p, base * scale + int(t) - p, im.width, im.height]
        blob.append(np.array(head, "<i2").tobytes() + a.astype(np.uint8).tobytes() + out.astype(np.uint8).tobytes())
    (DST / "fonts" / f"{name}x{scale}.bytes").write_bytes(b"".join(blob))


def copy_data():
    """data/*.json (sự kiện, địa điểm) -> Resources/Data, game đọc bằng Resources.Load<TextAsset>."""
    src, out = ROOT / "data", ROOT / "unity/ShipperSaiGon/Assets/Resources/Data"
    out.mkdir(parents=True, exist_ok=True)
    n = 0
    for p in src.glob("*.json"):
        shutil.copy2(p, out / p.name)
        n += 1
    return n


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    nd = copy_data()
    print(f"chép {nd} file dữ liệu -> Resources/Data")
    n = copy_art()
    copy_override()
    prune()
    g12 = build_font(12)  # font pixel: chỉ còn logo ở menu dùng
    for name in SMOOTH:
        for s in SCALES:
            build_smooth(name, s)
    print(f"chép {n} file, font pixel {g12} ký tự, chữ mịn {len(SMOOTH)} cỡ x {len(SCALES)} mức -> {DST}")


if __name__ == "__main__":
    main()
