"""Bộ đồ Tết bày phòng (bản lễ mỗi tháng, LeTem.cs): lấy lại hình lễ đang bày ngoài phố (LimeZu, make_le_v22.py) làm đồ trong phòng, cắt sát mép.
Chạy: python art/src/make_le_tet_v23.py  -> art/final/props/room2-le-*.png"""
from pathlib import Path
from PIL import Image
R = Path(__file__).resolve().parents[2] / "art/final"
DO = {"cuc": "tet-cuc", "dua": "tet-dua", "den": "lantern-coc-do", "tac": "tet-quat", "day": "tet-string", "banh": "tet-banh", "mam": "tet-mam", "trong": "trong-to", "dao": "tet-dao-to", "lan": "lion0"}
for k, v in DO.items():
    im = Image.open(R / f"fest/{v}.png").convert("RGBA")
    im = im.crop(im.getbbox())
    if k == "day":  # phòng hai cửa sổ chỉ còn 46 điểm tường trống ở giữa: bớt mấy khúc dây trơn giữa hai lá cờ
        cot = [x for x in range(im.width) if not (x < 4 or x > 67 or 12 <= x <= 17 or 54 <= x <= 59 or 25 <= x <= 27 or 44 <= x <= 46)]; o = Image.new("RGBA", (len(cot), im.height))
        for i, x in enumerate(cot): o.paste(im.crop((x, 0, x + 1, im.height)), (i, 0))
        im = o
    im.save(R / f"props/room2-le-{k}.png")
    print(k, im.size, end="  ")
print()
